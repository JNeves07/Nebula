using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Groups;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
public sealed class GroupsController : ControllerBase
{
    private readonly StudyGroupService _groups;
    private readonly ICurrentUser _current;

    public GroupsController(StudyGroupService groups, ICurrentUser current)
    {
        _groups = groups;
        _current = current;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GroupResponse>>> List(
        [FromQuery] GroupQuery query,
        CancellationToken ct) =>
        Ok(await _groups.ListAsync(_current.RequireId(), query, ct));

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<GroupResponse>>> Mine(CancellationToken ct) =>
        Ok(await _groups.MineAsync(_current.RequireId(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await _groups.GetAsync(_current.RequireId(), id, ct));

    [HttpPost]
    public async Task<ActionResult<GroupResponse>> Create(CreateGroupRequest request, CancellationToken ct) =>
        Ok(await _groups.CreateAsync(_current.RequireId(), request, ct));

    [HttpPost("{id:guid}/join")]
    public async Task<ActionResult<GroupResponse>> Join(Guid id, CancellationToken ct) =>
        Ok(await _groups.JoinAsync(_current.RequireId(), id, ct));

    [HttpPost("{id:guid}/leave")]
    public async Task<ActionResult<GroupResponse>> Leave(Guid id, CancellationToken ct) =>
        Ok(await _groups.LeaveAsync(_current.RequireId(), id, ct));
}
