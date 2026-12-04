using Nebula.Domain.Common;

namespace Nebula.Domain.Marketplace;

/// <summary>Anúncio de material acadêmico para venda, troca ou doação.</summary>
public sealed class Listing : Entity
{
    private Listing()
    {
    }

    private Listing(
        Guid sellerId,
        string title,
        string description,
        ListingKind kind,
        ListingCondition condition,
        decimal? price,
        string category)
    {
        SellerId = sellerId;
        Title = title;
        Description = description;
        Kind = kind;
        Condition = condition;
        Price = price;
        Category = category;
    }

    public Guid SellerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public ListingKind Kind { get; private set; }

    public ListingCondition Condition { get; private set; }

    public decimal? Price { get; private set; }

    public string Category { get; private set; } = string.Empty;

    public ListingStatus Status { get; private set; } = ListingStatus.Available;

    public Guid? ReservedForId { get; private set; }

    public static Listing Create(
        Guid sellerId,
        string title,
        string description,
        ListingKind kind,
        ListingCondition condition,
        decimal? price,
        string category)
    {
        if (kind == ListingKind.Sale && (price is null || price <= 0))
        {
            throw DomainException.Validation("price", "é obrigatório e positivo para venda.");
        }

        if (kind != ListingKind.Sale && price is not null)
        {
            throw DomainException.Validation("price", "só é permitido em anúncios de venda.");
        }

        return new Listing(
            Guard.NotEmpty(sellerId, "sellerId"),
            Guard.NotBlank(title, "title", 3, 120),
            Guard.NotBlank(description, "description", 10, 2000),
            kind,
            condition,
            price,
            Guard.NotBlank(category, "category", 2, 60));
    }

    public void Reserve(Guid buyerId)
    {
        if (Status != ListingStatus.Available)
        {
            throw DomainException.Conflict("listing_unavailable", "O anúncio não está disponível.");
        }

        if (buyerId == SellerId)
        {
            throw DomainException.Validation("buyerId", "o vendedor não pode reservar o próprio anúncio.");
        }

        Status = ListingStatus.Reserved;
        ReservedForId = Guard.NotEmpty(buyerId, "buyerId");
    }

    public void Complete(Guid actorId)
    {
        EnsureParticipant(actorId);
        if (Status != ListingStatus.Reserved)
        {
            throw DomainException.Conflict("listing_not_reserved", "O anúncio precisa estar reservado para ser concluído.");
        }

        Status = ListingStatus.Completed;
    }

    public void Cancel(Guid actorId)
    {
        EnsureParticipant(actorId);
        if (Status == ListingStatus.Completed)
        {
            throw DomainException.Conflict("listing_completed", "Anúncio concluído não pode ser cancelado.");
        }

        Status = ListingStatus.Cancelled;
        ReservedForId = null;
    }

    public void Update(string title, string description, ListingCondition condition, string category)
    {
        if (Status == ListingStatus.Completed)
        {
            throw DomainException.Conflict("listing_completed", "Anúncio concluído não pode ser editado.");
        }

        Title = Guard.NotBlank(title, "title", 3, 120);
        Description = Guard.NotBlank(description, "description", 10, 2000);
        Condition = condition;
        Category = Guard.NotBlank(category, "category", 2, 60);
    }

    private void EnsureParticipant(Guid actorId)
    {
        if (actorId != SellerId && actorId != ReservedForId)
        {
            throw DomainException.Forbidden("Apenas o vendedor ou o comprador podem alterar este anúncio.");
        }
    }
}
