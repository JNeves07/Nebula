using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Common;
using Nebula.Domain.Identity;

namespace Nebula.Application.Identity;

public sealed class IdentityService
{
    /// <summary>
    /// Hash de referência usado quando o e-mail não existe. Mantém o custo do PBKDF2
    /// constante e evita revelar, pelo tempo de resposta, quais contas estão cadastradas.
    /// </summary>
    private const string DummyHash =
        "pbkdf2-sha256$100000$TmVidWxhRHVtbXlTYWx0MQ==$3jzBOTOnFmrEgB9gUBCVm/qheJje7vtIpoRTSF/1reg=";

    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IClock _clock;

    public IdentityService(
        IApplicationDbContext db,
        IPasswordHasher hasher,
        ITokenService tokens,
        IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<AccountResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        PasswordPolicy.Ensure(request.Password);
        var email = Email.Create(request.Email);

        var exists = await _db.Accounts.AnyAsync(a => a.Email == email, ct);
        if (exists)
        {
            throw DomainException.Conflict("email_in_use", "Já existe uma conta com este e-mail.");
        }

        var account = Account.Create(
            email.Value,
            request.Name,
            _hasher.Hash(request.Password),
            AccountRole.Student);

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync(ct);
        return Map(account);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? client = null, CancellationToken ct = default)
    {
        var email = Email.Create(request.Email);
        var account = await _db.Accounts
            .Include(a => a.RefreshTokens)
            .SingleOrDefaultAsync(a => a.Email == email, ct);

        if (account is null)
        {
            _hasher.Verify(request.Password, DummyHash);
            throw new DomainException("invalid_credentials", "E-mail ou senha inválidos.", 401);
        }

        if (!_hasher.Verify(request.Password, account.PasswordHash))
        {
            throw new DomainException("invalid_credentials", "E-mail ou senha inválidos.", 401);
        }

        if (!account.IsActive)
        {
            throw new DomainException("account_inactive", "Esta conta está desativada.", 403);
        }

        var pair = IssueTokens(account, client);
        await _db.SaveChangesAsync(ct);
        return ToAuth(account, pair);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, string? client = null, CancellationToken ct = default)
    {
        var hash = _tokens.HashRefreshToken(request.RefreshToken);
        var account = await _db.Accounts
            .Include(a => a.RefreshTokens)
            .SingleOrDefaultAsync(a => a.RefreshTokens.Any(t => t.TokenHash == hash), ct);

        var current = account?.FindRefreshToken(hash);
        if (account is null || current is null || !current.IsActive || !account.IsActive)
        {
            throw new DomainException("invalid_refresh_token", "Refresh token inválido ou expirado.", 401);
        }

        current.Revoke();
        var pair = IssueTokens(account, client);
        await _db.SaveChangesAsync(ct);
        return ToAuth(account, pair);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        var hash = _tokens.HashRefreshToken(request.RefreshToken);
        var account = await _db.Accounts
            .Include(a => a.RefreshTokens)
            .SingleOrDefaultAsync(a => a.RefreshTokens.Any(t => t.TokenHash == hash), ct);

        account?.RevokeRefreshToken(hash);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<AccountResponse> GetAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _db.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct)
            ?? throw DomainException.NotFound("Conta", id);
        return Map(account);
    }

    public async Task<AccountResponse> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken ct = default)
    {
        if (!Enum.TryParse<AccountRole>(request.Role, ignoreCase: true, out var role))
        {
            throw DomainException.Validation("role", "valor inválido.");
        }

        var account = await _db.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct)
            ?? throw DomainException.NotFound("Conta", id);

        account.ChangeRole(role);
        await _db.SaveChangesAsync(ct);
        return Map(account);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _db.Accounts
            .Include(a => a.RefreshTokens)
            .SingleOrDefaultAsync(a => a.Id == id, ct)
            ?? throw DomainException.NotFound("Conta", id);

        account.Deactivate();
        await _db.SaveChangesAsync(ct);
    }

    private TokenPair IssueTokens(Account account, string? client)
    {
        var pair = _tokens.CreateTokens(account, client);
        var hash = _tokens.HashRefreshToken(pair.RefreshToken);
        var token = RefreshToken.Issue(account.Id, hash, pair.RefreshTokenExpiresAt, client);
        account.RefreshTokens.Add(token);
        _db.RefreshTokens.Add(token);
        return pair;
    }

    private static AuthResponse ToAuth(Account account, TokenPair pair) =>
        new(
            Map(account),
            pair.AccessToken,
            pair.AccessTokenExpiresAt,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAt);

    private static AccountResponse Map(Account account) =>
        new(account.Id, account.Email.Value, account.Name.Value, account.Role.ToString(), account.IsActive, account.CreatedAt);
}
