using System.Net.Http.Json;

namespace Nebula.Tests.Integration;

public sealed class ForwardedHeadersTests
{
    [Fact]
    public async Task Trusted_proxy_header_makes_https_required_pass()
    {
        using var factory = new NebulaApiFactory(requireHttps: true, trustAllForwardedHeaders: true);
        var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.10");
        request.Content = JsonContent.Create(new { email = "aluno@nebula.dev", password = "Nebula@123" });

        var response = await client.SendAsync(request);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}
