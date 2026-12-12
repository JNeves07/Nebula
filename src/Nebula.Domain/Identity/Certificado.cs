using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

public sealed class Certificado : Entity
{
    private Certificado() { }

    private Certificado(Guid usuarioId, Guid cursoId, string codigoHash, string? qrCodeUrl, string versao)
    {
        UsuarioId = usuarioId;
        CursoId = cursoId;
        CodigoHash = codigoHash;
        QrCodeUrl = qrCodeUrl;
        Versao = versao;
    }

    public Guid UsuarioId { get; private set; }
    public Guid CursoId { get; private set; }
    public string CodigoHash { get; private set; } = string.Empty;
    public string? QrCodeUrl { get; private set; }
    public string Versao { get; private set; } = "1.0";
    public DateTimeOffset? ValidadoEm { get; private set; }
    public DateTimeOffset EmitidoEm { get; private set; } = DateTimeOffset.UtcNow;

    public static Certificado Criar(Guid usuarioId, Guid cursoId, string codigoHash, string? qrCodeUrl = null) =>
        new(usuarioId, cursoId, codigoHash, qrCodeUrl, "1.0");

    public void MarcarComoValidado() => ValidadoEm = DateTimeOffset.UtcNow;
}
