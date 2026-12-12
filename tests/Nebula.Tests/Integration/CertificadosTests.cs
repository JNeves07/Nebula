using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Nebula.Tests.Integration;

public sealed class CertificadosTests
{
    [Fact]
    public async Task Emitir_certificado_retorna_codigo_hash()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        // Cadastra um usuário
        var email = $"cert-{Guid.NewGuid():N}@nebula.dev";
        var registro = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            name = "Usuário Teste",
            password = "Teste@123"
        });
        registro.EnsureSuccessStatusCode();

        var tokenJson = await registro.Content.ReadFromJsonAsync<JsonElement>();
        var token = tokenJson.GetProperty("accessToken").GetString()!;
        var usuarioId = tokenJson.GetProperty("usuarioId").GetGuid();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Emite certificado
        var resposta = await client.PostAsync($"/api/certificados/emitir?usuarioId={usuarioId}&cursoId={Guid.NewGuid()}", null);
        resposta.EnsureSuccessStatusCode();

        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("codigoHash").GetString()));
    }

    [Fact]
    public async Task Validar_certificado_retorna_dados()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var email = $"cert2-{Guid.NewGuid():N}@nebula.dev";
        var registro = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            name = "Usuário Teste 2",
            password = "Teste@123"
        });
        registro.EnsureSuccessStatusCode();

        var tokenJson = await registro.Content.ReadFromJsonAsync<JsonElement>();
        var token = tokenJson.GetProperty("accessToken").GetString()!;
        var usuarioId = tokenJson.GetProperty("usuarioId").GetGuid();
        var cursoId = Guid.NewGuid();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var emitir = await client.PostAsync($"/api/certificados/emitir?usuarioId={usuarioId}&cursoId={cursoId}", null);
        emitir.EnsureSuccessStatusCode();
        var codigoHash = await emitir.Content.ReadFromJsonAsync<JsonElement>();
        var hash = codigoHash.GetProperty("codigoHash").GetString()!;

        // Valida o certificado (sem token)
        using var client2 = factory.CreateClient();
        var validar = await client2.GetAsync($"/api/certificados/validar/{hash}");
        validar.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, validar.StatusCode);
    }
}
