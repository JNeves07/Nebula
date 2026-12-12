namespace Nebula.Application.Identity;

public sealed record CertificadoDto(
    Guid Id,
    Guid UsuarioId,
    Guid CursoId,
    string CodigoHash,
    string? QrCodeUrl,
    string Versao,
    DateTimeOffset? ValidadoEm,
    DateTimeOffset EmitidoEm);

namespace Nebula.Application.Marketplace;

public sealed record ComissaoDto(
    Guid Id,
    Guid VendedorId,
    Guid ListingId,
    decimal ValorVendaCents,
    decimal Percentual,
    decimal ValorComissaoCents,
    string Status,
    DateTimeOffset? PagoEm);
