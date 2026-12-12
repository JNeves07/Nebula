using Nebula.Application.Abstractions;
using Nebula.Domain.Identity;

namespace Nebula.Application.Identity;

public sealed class CertificadoService
{
    private readonly IApplicationDbContext _db;

    public CertificadoService(IApplicationDbContext db) => _db = db;

    public async Task<Certificado> EmitirAsync(Guid usuarioId, Guid cursoId, CancellationToken ct = default)
    {
        var codigoHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{usuarioId}:{cursoId}:{DateTimeOffset.UtcNow:O}")))
            .Substring(0, 32);

        var certificado = Certificado.Criar(usuarioId, cursoId, codigoHash);
        _db.Certificados.Add(certificado);
        await _db.SaveChangesAsync(ct);
        return certificado;
    }

    public async Task<Certificado?> ValidarAsync(string codigoHash, CancellationToken ct = default)
    {
        var cert = await _db.Certificados
            .FirstOrDefaultAsync(c => c.CodigoHash == codigoHash, ct);
        if (cert is null) return null;
        cert.MarcarComoValidado();
        await _db.SaveChangesAsync(ct);
        return cert;
    }
}
