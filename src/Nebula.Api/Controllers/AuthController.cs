using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nebula.Application.Abstractions;
using Nebula.Application.Identity;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IdentityService _identity;
    private readonly ICurrentUser _current;

    public AuthController(IdentityService identity, ICurrentUser current)
    {
        _identity = identity;
        _current = current;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AccountResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Ok(await _identity.RegisterAsync(request, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var client = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _identity.LoginAsync(request, client, ct));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var client = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _identity.RefreshAsync(request, client, ct));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken ct)
    {
        await _identity.LogoutAsync(request, ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountResponse>> Me(CancellationToken ct) =>
        Ok(await _identity.GetAsync(_current.RequireId(), ct));

    [HttpPatch("accounts/{id:guid}/role")]
    [Authorize(Policy = "Admin")]
    public async Task<ActionResult<AccountResponse>> ChangeRole(
        Guid id,
        ChangeRoleRequest request,
        CancellationToken ct) =>
        Ok(await _identity.ChangeRoleAsync(id, request, ct));

    [HttpPost("accounts/{id:guid}/deactivate")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _identity.DeactivateAsync(id, ct);
        return NoContent();
    }
}
