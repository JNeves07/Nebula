using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

public sealed class Comissao : Entity
{
    private Comissao() { }

    private Comissao(Guid vendedorId, Guid listingId, decimal valorVendaCents, decimal percentual, decimal valorComissaoCents)
    {
        VendedorId = vendedorId;
        ListingId = listingId;
        ValorVendaCents = valorVendaCents;
        Percentual = percentual;
        ValorComissaoCents = valorComissaoCents;
    }

    public Guid VendedorId { get; private set; }
    public Guid ListingId { get; private set; }
    public decimal ValorVendaCents { get; private set; }
    public decimal Percentual { get; private set; }
    public decimal ValorComissaoCents { get; private set; }
    public string Status { get; private set; } = "pendente";
    public DateTimeOffset? PagoEm { get; private set; }

    public static Comissao Criar(Guid vendedorId, Guid listingId, decimal valorVendaCents, decimal percentual) =>
        new(vendedorId, listingId, valorVendaCents, percentual, Math.Round(valorVendaCents * percentual / 100, 2));

    public void Pagar() => (Status, PagoEm) = ("pago", DateTimeOffset.UtcNow);
    public void Cancelar() => Status = "cancelado";
}
