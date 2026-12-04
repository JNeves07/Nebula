using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

/// <summary>Token de atualização opaco, persistido apenas como hash.</summary>
public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    private RefreshToken(Guid accountId, string tokenHash, DateTimeOffset expiresAt, string createdBy)
    {
        AccountId = accountId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedBy = createdBy;
    }

    public Guid AccountId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public string CreatedBy { get; private set; } = "unknown";

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow;

    public static RefreshToken Issue(Guid accountId, string tokenHash, DateTimeOffset expiresAt, string? createdBy = null) =>
        new(
            Guard.NotEmpty(accountId, "accountId"),
            Guard.NotBlank(tokenHash, "tokenHash", 16, 128),
            expiresAt,
            string.IsNullOrWhiteSpace(createdBy) ? "unknown" : createdBy.Trim());

    public void Revoke() => RevokedAt ??= DateTimeOffset.UtcNow;
}
