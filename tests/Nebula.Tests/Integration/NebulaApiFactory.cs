using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Nebula.Tests.Integration;

/// <summary>Cada teste recebe um banco SQLite próprio para isolamento total.</summary>
public sealed class NebulaApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"nebula-tests-{Guid.NewGuid():N}.db");
    private readonly bool _requireHttps;
    private readonly bool _trustAllForwardedHeaders;

    public NebulaApiFactory(bool requireHttps = false, bool trustAllForwardedHeaders = false)
    {
        _requireHttps = requireHttps;
        _trustAllForwardedHeaders = trustAllForwardedHeaders;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("Security:RequireHttps", _requireHttps ? "true" : "false");
        builder.UseSetting("Security:TrustAllForwardedHeaders", _trustAllForwardedHeaders ? "true" : "false");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        try
        {
            File.Delete(_dbPath);
        }
        catch (IOException)
        {
            // O SQLite pode manter o arquivo preso por alguns instantes; o SO limpa o temp.
        }
    }
}
