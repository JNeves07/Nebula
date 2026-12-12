using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Academic;
using Nebula.Domain.Agenda;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Groups;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Infrastructure.Persistence;

public sealed class NebulaDbContext : DbContext, IApplicationDbContext
{
    public NebulaDbContext(DbContextOptions<NebulaDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<Certificado> Certificados => Set<Certificado>();

    public DbSet<Comissao> Comissoes => Set<Comissao>();

    public DbSet<Plano> Planos => Set<Plano>();

    public DbSet<Assinatura> Assinaturas => Set<Assinatura>();

    public DbSet<ComissaoConfig> ComissaoConfigs => Set<ComissaoConfig>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<StudyGroup> StudyGroups => Set<StudyGroup>();

    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();

    public DbSet<ProjectProposal> ProjectProposals => Set<ProjectProposal>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<ReviewComment> ReviewComments => Set<ReviewComment>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <summary>
    /// O SQLite não ordena nem compara <see cref="DateTimeOffset"/> nativamente.
    /// Persistimos como binário (ticks UTC + offset), que preserva a ordem cronológica.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .Properties<DateTimeOffset>()
            .HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();

        base.ConfigureConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NebulaDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
