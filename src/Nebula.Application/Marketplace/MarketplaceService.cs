using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Common;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Application.Marketplace;

public sealed class MarketplaceService
{
    private readonly IApplicationDbContext _db;

    public MarketplaceService(IApplicationDbContext db) => _db = db;

    public async Task<ListingResponse> CreateAsync(Guid sellerId, CreateListingRequest request, CancellationToken ct = default)
    {
        var listing = Listing.Create(
            sellerId,
            request.Title,
            request.Description,
            Parse<ListingKind>(request.Kind, "kind"),
            Parse<ListingCondition>(request.Condition, "condition"),
            request.Price,
            request.Category);

        _db.Listings.Add(listing);
        await _db.SaveChangesAsync(ct);

        var seller = await _db.Accounts.SingleAsync(a => a.Id == sellerId, ct);
        return Map(listing, seller);
    }

    public async Task<PagedResult<ListingResponse>> SearchAsync(ListingQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        IQueryable<Listing> filtered = _db.Listings.Where(l => l.Status == ListingStatus.Available);

        if (!string.IsNullOrWhiteSpace(query.Kind))
        {
            var kind = Parse<ListingKind>(query.Kind, "kind");
            filtered = filtered.Where(l => l.Kind == kind);
        }

        if (!string.IsNullOrWhiteSpace(query.Condition))
        {
            var condition = Parse<ListingCondition>(query.Condition, "condition");
            filtered = filtered.Where(l => l.Condition == condition);
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            filtered = filtered.Where(l => l.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            filtered = filtered.Where(l => l.Title.Contains(term) || l.Description.Contains(term));
        }

        var total = await filtered.CountAsync(ct);
        var items = await filtered
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var sellerIds = items.Select(l => l.SellerId).Distinct().ToList();
        var sellers = await _db.Accounts
            .Where(a => sellerIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);

        var responses = items
            .Select(l => Map(l, sellers.GetValueOrDefault(l.SellerId)))
            .ToList();

        return new PagedResult<ListingResponse>(responses, page, pageSize, total);
    }

    public async Task<IReadOnlyList<ListingResponse>> MineAsync(Guid sellerId, CancellationToken ct = default)
    {
        var items = await _db.Listings
            .Where(l => l.SellerId == sellerId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);

        var seller = await _db.Accounts.SingleAsync(a => a.Id == sellerId, ct);
        return items.Select(l => Map(l, seller)).ToList();
    }

    public async Task<ListingResponse> ReserveAsync(Guid buyerId, Guid listingId, CancellationToken ct = default)
    {
        var (listing, seller) = await LoadAsync(listingId, ct);
        listing.Reserve(buyerId);
        await _db.SaveChangesAsync(ct);
        return Map(listing, seller);
    }

    public async Task<ListingResponse> CompleteAsync(Guid actorId, Guid listingId, CancellationToken ct = default)
    {
        var (listing, seller) = await LoadAsync(listingId, ct);
        listing.Complete(actorId);
        await _db.SaveChangesAsync(ct);
        return Map(listing, seller);
    }

    public async Task<ListingResponse> CancelAsync(Guid actorId, Guid listingId, CancellationToken ct = default)
    {
        var (listing, seller) = await LoadAsync(listingId, ct);
        listing.Cancel(actorId);
        await _db.SaveChangesAsync(ct);
        return Map(listing, seller);
    }

    public async Task<ListingResponse> UpdateAsync(Guid actorId, Guid listingId, UpdateListingRequest request, CancellationToken ct = default)
    {
        var (listing, seller) = await LoadAsync(listingId, ct);
        if (listing.SellerId != actorId)
        {
            throw DomainException.Forbidden("Apenas o vendedor pode editar o anúncio.");
        }

        listing.Update(
            request.Title,
            request.Description,
            Parse<ListingCondition>(request.Condition, "condition"),
            request.Category);

        await _db.SaveChangesAsync(ct);
        return Map(listing, seller);
    }

    private async Task<(Listing Listing, Account Seller)> LoadAsync(Guid listingId, CancellationToken ct)
    {
        var listing = await _db.Listings.SingleOrDefaultAsync(l => l.Id == listingId, ct)
            ?? throw DomainException.NotFound("Anúncio", listingId);

        var seller = await _db.Accounts.SingleAsync(a => a.Id == listing.SellerId, ct);
        return (listing, seller);
    }

    private static TEnum Parse<TEnum>(string? value, string field)
        where TEnum : struct, Enum
    {
        if (!Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
        {
            throw DomainException.Validation(field, "valor inválido.");
        }

        return parsed;
    }

    private static ListingResponse Map(Listing listing, Account? seller) =>
        new(
            listing.Id,
            listing.SellerId,
            seller?.Name.Value ?? "Conta removida",
            listing.Title,
            listing.Description,
            listing.Kind.ToString(),
            listing.Condition.ToString(),
            listing.Price,
            listing.Category,
            listing.Status.ToString(),
            listing.ReservedForId,
            listing.CreatedAt);
}
