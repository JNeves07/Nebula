using System.Security.Claims;
using Nebula.Application.Abstractions;

namespace Nebula.Api.Security;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public Guid? Id =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email);

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid RequireId() => Id ?? throw new UnauthorizedAccessException("Autenticação necessária.");

    public bool IsInRole(params string[] roles) =>
        roles.Any(role => Principal?.IsInRole(role) == true);
}
