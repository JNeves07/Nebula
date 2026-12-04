using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Dashboard;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboard;
    private readonly ICurrentUser _current;

    public DashboardController(DashboardService dashboard, ICurrentUser current)
    {
        _dashboard = dashboard;
        _current = current;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get(CancellationToken ct) =>
        Ok(await _dashboard.BuildAsync(_current.RequireId(), _current.Role ?? string.Empty, ct));
}
