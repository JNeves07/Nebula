namespace Nebula.Application.Identity;

public sealed record RegisterRequest(string Email, string Name, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record ChangeRoleRequest(string Role);

public sealed record AccountResponse(
    Guid Id,
    string Email,
    string Name,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record AuthResponse(
    AccountResponse Account,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
