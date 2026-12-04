using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

/// <summary>Conta de acesso. A senha é armazenada apenas como hash PBKDF2.</summary>
public sealed class Account : Entity
{
    private Account()
    {
    }

    private Account(Email email, PersonName name, string passwordHash, AccountRole role)
    {
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        Role = role;
    }

    public Email Email { get; private set; } = null!;

    public PersonName Name { get; private set; } = null!;

    public string PasswordHash { get; private set; } = string.Empty;

    public AccountRole Role { get; private set; }

    public bool IsActive { get; private set; } = true;

    public List<RefreshToken> RefreshTokens { get; private set; } = new();

    public static Account Create(string email, string name, string passwordHash, AccountRole role = AccountRole.Student) =>
        new(
            Email.Create(email),
            PersonName.Create(name),
            Guard.NotBlank(passwordHash, "passwordHash", 20, 500),
            role);

    public void Rename(string name) => Name = PersonName.Create(name);

    public void ChangePassword(string passwordHash) =>
        PasswordHash = Guard.NotBlank(passwordHash, "passwordHash", 20, 500);

    public void ChangeRole(AccountRole role) => Role = role;

    public void Deactivate()
    {
        IsActive = false;
        RevokeAllRefreshTokens();
    }

    public void Reactivate() => IsActive = true;

    public RefreshToken? FindRefreshToken(string tokenHash) =>
        RefreshTokens.FirstOrDefault(token => token.TokenHash == tokenHash);

    public void RevokeRefreshToken(string tokenHash) => FindRefreshToken(tokenHash)?.Revoke();

    public void RevokeAllRefreshTokens()
    {
        foreach (var token in RefreshTokens)
        {
            token.Revoke();
        }
    }
}
