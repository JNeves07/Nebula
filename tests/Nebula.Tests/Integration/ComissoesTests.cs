using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Nebula.Tests.Integration;

public sealed class ComissoesTests
{
    [Fact]
    public async Task Gerar_comissao_retorna_valor_calculado()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var email = $"com-{Guid.NewGuid():N}@nebula.dev";
        var registro = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            name = "Vendedor Teste",
            password = "Teste@123"
        });
        registro.EnsureSuccessStatusCode();

        var tokenJson = await registro.Content.ReadFromJsonAsync<JsonElement>();
        var token = tokenJson.GetProperty("accessToken").GetString()!;
        var vendedorId = tokenJson.GetProperty("usuarioId").GetGuid();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Gera comissão (10% de 10000 centavos = 1000 centavos)
        var resposta = await client.PostAsync(
            $"/api/comissoes/gerar?vendedorId={vendedorId}&listingId={Guid.NewGuid()}&valorVendaCents=10000",
            null);
        resposta.EnsureSuccessStatusCode();

        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(1000m, json.GetProperty("valorComissaoCents").GetDecimal());
    }

    [Fact]
    public async Task Pagar_comissao_sem_token_retorna_401()
    {
        using var factory = new NebulaApiFactory();
        var client = factory.CreateClient();

        var resposta = await client.PostAsync("/api/comissoes/00000000-0000-0000-0000-000000000001/pagar", null);
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }
}
