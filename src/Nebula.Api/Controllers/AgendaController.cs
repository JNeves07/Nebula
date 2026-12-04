using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Agenda;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/agenda")]
[Authorize]
public sealed class AgendaController : ControllerBase
{
    private readonly AgendaService _agenda;
    private readonly ICurrentUser _current;

    public AgendaController(AgendaService agenda, ICurrentUser current)
    {
        _agenda = agenda;
        _current = current;
    }

    [HttpGet("tasks")]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> List(
        [FromQuery] bool includeCompleted = false,
        CancellationToken ct = default) =>
        Ok(await _agenda.ListAsync(_current.RequireId(), includeCompleted, ct));

    [HttpPost("tasks")]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken ct) =>
        Ok(await _agenda.CreateAsync(_current.RequireId(), request, ct));

    [HttpPut("tasks/{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken ct) =>
        Ok(await _agenda.UpdateAsync(_current.RequireId(), id, request, ct));

    [HttpPost("tasks/{id:guid}/complete")]
    public async Task<ActionResult<TaskResponse>> Complete(Guid id, CancellationToken ct) =>
        Ok(await _agenda.CompleteAsync(_current.RequireId(), id, ct));

    [HttpPost("tasks/{id:guid}/reopen")]
    public async Task<ActionResult<TaskResponse>> Reopen(Guid id, CancellationToken ct) =>
        Ok(await _agenda.ReopenAsync(_current.RequireId(), id, ct));

    [HttpDelete("tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _agenda.DeleteAsync(_current.RequireId(), id, ct);
        return NoContent();
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AgendaStats>> Stats(CancellationToken ct) =>
        Ok(await _agenda.StatsAsync(_current.RequireId(), ct));
}
