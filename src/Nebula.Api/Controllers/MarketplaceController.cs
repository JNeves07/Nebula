using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Marketplace;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/marketplace")]
[Authorize]
public sealed class MarketplaceController : ControllerBase
{
    private readonly MarketplaceService _marketplace;
    private readonly ICurrentUser _current;

    public MarketplaceController(MarketplaceService marketplace, ICurrentUser current)
    {
        _marketplace = marketplace;
        _current = current;
    }

    [HttpGet("listings")]
    public async Task<ActionResult<PagedResult<ListingResponse>>> Search(
        [FromQuery] ListingQuery query,
        CancellationToken ct) =>
        Ok(await _marketplace.SearchAsync(query, ct));

    [HttpGet("listings/mine")]
    public async Task<ActionResult<IReadOnlyList<ListingResponse>>> Mine(CancellationToken ct) =>
        Ok(await _marketplace.MineAsync(_current.RequireId(), ct));

    [HttpPost("listings")]
    public async Task<ActionResult<ListingResponse>> Create(
        CreateListingRequest request,
        CancellationToken ct) =>
        Ok(await _marketplace.CreateAsync(_current.RequireId(), request, ct));

    [HttpPatch("listings/{id:guid}")]
    public async Task<ActionResult<ListingResponse>> Update(
        Guid id,
        UpdateListingRequest request,
        CancellationToken ct) =>
        Ok(await _marketplace.UpdateAsync(_current.RequireId(), id, request, ct));

    [HttpPost("listings/{id:guid}/reserve")]
    public async Task<ActionResult<ListingResponse>> Reserve(Guid id, CancellationToken ct) =>
        Ok(await _marketplace.ReserveAsync(_current.RequireId(), id, ct));

    [HttpPost("listings/{id:guid}/complete")]
    public async Task<ActionResult<ListingResponse>> Complete(Guid id, CancellationToken ct) =>
        Ok(await _marketplace.CompleteAsync(_current.RequireId(), id, ct));

    [HttpPost("listings/{id:guid}/cancel")]
    public async Task<ActionResult<ListingResponse>> Cancel(Guid id, CancellationToken ct) =>
        Ok(await _marketplace.CancelAsync(_current.RequireId(), id, ct));
}
