using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Nebula.Tests.Integration;

public sealed class ApiFlowTests
{
    private const string DemoPassword = "Nebula@123";

    private static async Task<string> LoginAsync(HttpClient client, string email, string password = DemoPassword)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("accessToken").GetString()!;
    }

    private static HttpClient Authorized(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Health_responde_200()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_sem_token_retorna_401()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_alimenta_dashboard_com_os_seis_contextos()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        var token = await LoginAsync(client, "aluno@nebula.dev");
        Authorized(client, token);

        var response = await client.GetAsync("/api/dashboard");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("aluno@nebula.dev", json.GetProperty("account").GetProperty("email").GetString());
        Assert.True(json.GetProperty("academic").GetProperty("activeEnrollments").GetInt32() >= 1);
        Assert.True(json.GetProperty("groups").GetInt32() >= 1);
        Assert.True(json.GetProperty("agenda").GetProperty("open").GetInt32() >= 1);
    }

    [Fact]
    public async Task Registro_cria_conta_e_me_retorna_dados()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        var email = $"novo-{Guid.NewGuid():N}@nebula.dev";

        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            name = "Conta Nova",
            password = "Teste@123"
        });
        register.EnsureSuccessStatusCode();

        var token = await LoginAsync(client, email, "Teste@123");
        Authorized(client, token);

        var me = await client.GetAsync("/api/auth/me");
        me.EnsureSuccessStatusCode();
        var json = await me.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(email, json.GetProperty("email").GetString());
        Assert.Equal("Student", json.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Marketplace_cria_e_encontra_anuncio()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        var token = await LoginAsync(client, "aluno@nebula.dev");
        Authorized(client, token);

        var title = $"Compêndio de Algoritmos {Guid.NewGuid():N}";
        var create = await client.PostAsJsonAsync("/api/marketplace/listings", new
        {
            title,
            description = "Material em ótimo estado para estudantes de computação.",
            kind = "Sale",
            condition = "Good",
            price = 39.9m,
            category = "Computação"
        });
        create.EnsureSuccessStatusCode();

        var search = await client.GetAsync($"/api/marketplace/listings?search={Uri.EscapeDataString(title)}");
        search.EnsureSuccessStatusCode();
        var json = await search.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, json.GetProperty("total").GetInt32());
        Assert.Equal(title, json.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Agenda_cria_conclui_e_estatifica()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        var token = await LoginAsync(client, "aluno@nebula.dev");
        Authorized(client, token);

        var create = await client.PostAsJsonAsync("/api/agenda/tasks", new
        {
            title = "Revisar artigo de avaliação",
            notes = "Ler a seção de resultados.",
            priority = "High",
            category = "Pesquisa",
            dueAt = DateTimeOffset.UtcNow.AddDays(2)
        });
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var complete = await client.PostAsync($"/api/agenda/tasks/{id}/complete", null);
        complete.EnsureSuccessStatusCode();

        var stats = await client.GetAsync("/api/agenda/stats");
        stats.EnsureSuccessStatusCode();
        var json = await stats.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(json.GetProperty("completed").GetInt32() >= 1);
    }

    [Fact]
    public async Task Aluno_nao_acessa_auditoria_mas_coordenacao_acessa()
    {
        using var factory = new NebulaApiFactory();

        var student = factory.CreateClient();
        Authorized(student, await LoginAsync(student, "aluno@nebula.dev"));
        var forbidden = await student.GetAsync("/api/evaluation/audit");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var coordinator = factory.CreateClient();
        Authorized(coordinator, await LoginAsync(coordinator, "coordenacao@nebula.dev"));
        var allowed = await coordinator.GetAsync("/api/evaluation/audit");
        allowed.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Professor_aprova_relatorio_em_analise()
    {
        using var factory = new NebulaApiFactory();

        var student = factory.CreateClient();
        Authorized(student, await LoginAsync(student, "aluno@nebula.dev"));
        var reports = await student.GetAsync("/api/evaluation/reports/mine");
        reports.EnsureSuccessStatusCode();
        var json = await reports.Content.ReadFromJsonAsync<JsonElement>();
        var reportId = json[0].GetProperty("id").GetGuid();

        var professor = factory.CreateClient();
        Authorized(professor, await LoginAsync(professor, "professor@nebula.dev"));
        var approve = await professor.PostAsJsonAsync(
            $"/api/evaluation/reports/{reportId}/review/approve",
            new { comment = "Trabalho consistente." });

        approve.EnsureSuccessStatusCode();
        var approved = await approve.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", approved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Aluno_nao_aprova_relatorio()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        Authorized(client, await LoginAsync(client, "aluno@nebula.dev"));

        var reports = await client.GetAsync("/api/evaluation/reports/mine");
        var json = await reports.Content.ReadFromJsonAsync<JsonElement>();
        var reportId = json[0].GetProperty("id").GetGuid();

        var response = await client.PostAsJsonAsync(
            $"/api/evaluation/reports/{reportId}/review/approve",
            new { comment = "Autoaprovação indevida." });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Respostas_incluem_cabecalhos_de_seguranca_e_sem_cache()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var health = await client.GetAsync("/health");
        health.EnsureSuccessStatusCode();
        Assert.Equal("nosniff", health.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", health.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", health.Headers.GetValues("Referrer-Policy").Single());
        Assert.False(health.Headers.Contains("Server"));

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "aluno@nebula.dev",
            password = DemoPassword
        });
        login.EnsureSuccessStatusCode();
        Assert.Contains("no-store", login.Headers.GetValues("Cache-Control").Single());

        var dashboard = await client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, dashboard.StatusCode);
        Assert.Contains("no-store", dashboard.Headers.GetValues("Cache-Control").Single());
    }

    [Fact]
    public async Task RequireHttps_rejeita_api_sem_tls_e_mantem_health()
    {
        using var factory = new NebulaApiFactory(requireHttps: true);
        var client = factory.CreateClient();

        var health = await client.GetAsync("/health");
        health.EnsureSuccessStatusCode();

        var response = await client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("https_required", json.GetProperty("title").GetString());
        Assert.Equal(400, json.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Desativacao_invalida_o_access_token_na_hora()
    {
        using var factory = new NebulaApiFactory();

        var student = factory.CreateClient();
        var studentAuth = await student.PostAsJsonAsync("/api/auth/login", new
        {
            email = "aluno@nebula.dev",
            password = DemoPassword
        });
        studentAuth.EnsureSuccessStatusCode();
        var studentJson = await studentAuth.Content.ReadFromJsonAsync<JsonElement>();
        var studentToken = studentJson.GetProperty("accessToken").GetString()!;
        var studentId = studentJson.GetProperty("account").GetProperty("id").GetGuid();
        Authorized(student, studentToken);
        (await student.GetAsync("/api/auth/me")).EnsureSuccessStatusCode();

        var admin = factory.CreateClient();
        Authorized(admin, await LoginAsync(admin, "admin@nebula.dev"));
        var deactivate = await admin.PostAsync($"/api/auth/accounts/{studentId}/deactivate", null);
        deactivate.EnsureSuccessStatusCode();

        var me = await student.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotaciona_e_revoga_o_token_anterior()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "aluno@nebula.dev",
            password = DemoPassword
        });
        login.EnsureSuccessStatusCode();
        var json = await login.Content.ReadFromJsonAsync<JsonElement>();
        var refreshToken = json.GetProperty("refreshToken").GetString()!;

        var first = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
        first.EnsureSuccessStatusCode();
        var rotated = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(refreshToken, rotated.GetProperty("refreshToken").GetString());

        var replay = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task Aluno_nao_cria_disciplina()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();
        Authorized(client, await LoginAsync(client, "aluno@nebula.dev"));

        var response = await client.PostAsJsonAsync("/api/academic/courses", new
        {
            code = $"SEG{Guid.NewGuid():N}"[..10],
            title = "Disciplina indevida",
            credits = 4
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
