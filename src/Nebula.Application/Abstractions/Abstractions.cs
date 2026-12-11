using Microsoft.EntityFrameworkCore;
using Nebula.Domain.Academic;
using Nebula.Domain.Agenda;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Groups;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Application.Abstractions;

/// <summary>Fronteira de persistência usada pelos casos de uso.</summary>
public interface IApplicationDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Plano> Planos { get; }
    DbSet<Assinatura> Assinaturas { get; }
    DbSet<Course> Courses { get; }
    DbSet<Enrollment> Enrollments { get; }
    DbSet<Listing> Listings { get; }
    DbSet<StudyGroup> StudyGroups { get; }
    DbSet<GroupMembership> GroupMemberships { get; }
    DbSet<ProjectProposal> ProjectProposals { get; }
    DbSet<Report> Reports { get; }
    DbSet<ReviewComment> ReviewComments { get; }
    DbSet<AuditEntry> AuditEntries { get; }
    DbSet<TaskItem> Tasks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public interface ICurrentUser
{
    Guid? Id { get; }
    string? Email { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }

    Guid RequireId();
    bool IsInRole(params string[] roles);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public sealed record TokenPair(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public interface ITokenService
{
    TokenPair CreateTokens(Account account, string? createdBy = null);
    string HashRefreshToken(string refreshToken);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
