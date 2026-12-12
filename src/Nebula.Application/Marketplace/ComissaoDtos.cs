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

public sealed record ComissaoConfigDto(
    string Categoria,
    decimal Percentual);
