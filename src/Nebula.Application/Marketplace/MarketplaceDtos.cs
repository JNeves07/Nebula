using Nebula.Application.Abstractions;

namespace Nebula.Application.Marketplace;

public sealed record CreateListingRequest(
    string Title,
    string Description,
    string Kind,
    string Condition,
    decimal? Price,
    string Category);

public sealed record UpdateListingRequest(
    string Title,
    string Description,
    string Condition,
    string Category);

public sealed record ListingResponse(
    Guid Id,
    Guid SellerId,
    string SellerName,
    string Title,
    string Description,
    string Kind,
    string Condition,
    decimal? Price,
    string Category,
    string Status,
    Guid? ReservedForId,
    DateTimeOffset CreatedAt);

public sealed record ListingQuery(
    string? Kind = null,
    string? Condition = null,
    string? Category = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 10);
