using Nebula.Domain.Common;
using Nebula.Domain.Marketplace;

namespace Nebula.Tests.Domain;

public sealed class MarketplaceTests
{
    [Fact]
    public void Venda_exige_preco_positivo()
    {
        Assert.Throws<DomainException>(() =>
            Listing.Create(Guid.NewGuid(), "Livro", "Descrição longa do livro", ListingKind.Sale, ListingCondition.Good, null, "Livros"));
    }

    [Fact]
    public void Doacao_nao_aceita_preco()
    {
        Assert.Throws<DomainException>(() =>
            Listing.Create(Guid.NewGuid(), "Livro", "Descrição longa do livro", ListingKind.Donation, ListingCondition.Good, 10m, "Livros"));
    }

    [Fact]
    public void Fluxo_de_reserva_e_conclusao()
    {
        var seller = Guid.NewGuid();
        var buyer = Guid.NewGuid();
        var listing = Listing.Create(seller, "Livro", "Descrição longa do livro", ListingKind.Sale, ListingCondition.Good, 30m, "Livros");

        listing.Reserve(buyer);
        Assert.Equal(ListingStatus.Reserved, listing.Status);
        Assert.Equal(buyer, listing.ReservedForId);

        listing.Complete(seller);
        Assert.Equal(ListingStatus.Completed, listing.Status);
    }

    [Fact]
    public void Vendedor_nao_reserva_o_proprio_anuncio()
    {
        var seller = Guid.NewGuid();
        var listing = Listing.Create(seller, "Livro", "Descrição longa do livro", ListingKind.Trade, ListingCondition.Good, null, "Livros");

        Assert.Throws<DomainException>(() => listing.Reserve(seller));
    }

    [Fact]
    public void Terceiro_nao_cancela_anuncio()
    {
        var listing = Listing.Create(Guid.NewGuid(), "Livro", "Descrição longa do livro", ListingKind.Sale, ListingCondition.Good, 20m, "Livros");
        Assert.Throws<DomainException>(() => listing.Cancel(Guid.NewGuid()));
    }
}
