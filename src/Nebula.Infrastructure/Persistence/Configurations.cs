using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nebula.Domain.Academic;
using Nebula.Domain.Agenda;
using Nebula.Domain.Common;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Groups;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Infrastructure.Persistence;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasColumnName("Email")
            .HasMaxLength(254)
            .IsRequired();

        builder.HasIndex(a => a.Email).IsUnique();

        builder.Property(a => a.Name)
            .HasConversion(name => name.Value, value => PersonName.Create(value))
            .HasColumnName("Name")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(a => a.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(a => a.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasMany(a => a.RefreshTokens)
            .WithOne()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.Property(t => t.CreatedBy).HasMaxLength(120);
    }
}

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).HasMaxLength(10).IsRequired();
        builder.HasIndex(c => c.Code).IsUnique();
        builder.Property(c => c.Title).HasMaxLength(120).IsRequired();
    }
}

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Grade).HasPrecision(4, 2);

        builder.HasOne(e => e.Course)
            .WithMany()
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();
    }
}

internal sealed class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.ToTable("Listings");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Title).HasMaxLength(120).IsRequired();
        builder.Property(l => l.Description).HasMaxLength(2000).IsRequired();
        builder.Property(l => l.Category).HasMaxLength(60).IsRequired();
        builder.Property(l => l.Price).HasPrecision(10, 2);
        builder.Property(l => l.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Condition).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(l => l.Status);
        builder.HasIndex(l => l.Category);
    }
}

internal sealed class StudyGroupConfiguration : IEntityTypeConfiguration<StudyGroup>
{
    public void Configure(EntityTypeBuilder<StudyGroup> builder)
    {
        builder.ToTable("StudyGroups");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Name).HasMaxLength(120).IsRequired();
        builder.Property(g => g.Subject).HasMaxLength(80).IsRequired();
        builder.Property(g => g.Description).HasMaxLength(1000).IsRequired();
        builder.Property(g => g.Location).HasMaxLength(120);
        builder.Property(g => g.Mode).HasConversion<string>().HasMaxLength(20);

        builder.HasMany(g => g.Memberships)
            .WithOne()
            .HasForeignKey(m => m.StudyGroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class GroupMembershipConfiguration : IEntityTypeConfiguration<GroupMembership>
{
    public void Configure(EntityTypeBuilder<GroupMembership> builder)
    {
        builder.ToTable("GroupMemberships");
        builder.HasKey(m => m.Id);
        builder.HasIndex(m => new { m.StudyGroupId, m.AccountId }).IsUnique();
    }
}

internal sealed class ProjectProposalConfiguration : IEntityTypeConfiguration<ProjectProposal>
{
    public void Configure(EntityTypeBuilder<ProjectProposal> builder)
    {
        builder.ToTable("ProjectProposals");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).HasMaxLength(140).IsRequired();
        builder.Property(p => p.Summary).HasMaxLength(2000).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(p => p.StudentId);
    }
}

internal sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Title).HasMaxLength(140).IsRequired();
        builder.Property(r => r.Content).HasMaxLength(20000).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(r => r.StudentId);
        builder.HasIndex(r => r.Status);

        builder.HasMany(r => r.Comments)
            .WithOne()
            .HasForeignKey(c => c.ReportId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReviewCommentConfiguration : IEntityTypeConfiguration<ReviewComment>
{
    public void Configure(EntityTypeBuilder<ReviewComment> builder)
    {
        builder.ToTable("ReviewComments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Message).HasMaxLength(2000).IsRequired();
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasMaxLength(80).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(80).IsRequired();
        builder.Property(a => a.Details).HasMaxLength(2000);
        builder.HasIndex(a => a.CreatedAt);
    }
}

internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).HasMaxLength(140).IsRequired();
        builder.Property(t => t.Notes).HasMaxLength(2000);
        builder.Property(t => t.Category).HasMaxLength(60).IsRequired();
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(t => t.OwnerId);
    }
}

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Email).HasMaxLength(254).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.Nome).HasMaxLength(120).IsRequired();
        builder.Property(u => u.Papel).HasMaxLength(30).IsRequired();
        builder.Property(u => u.Plano).HasMaxLength(30).IsRequired();
    }
}

internal sealed class PlanoConfiguration : IEntityTypeConfiguration<Plano>
{
    public void Configure(EntityTypeBuilder<Plano> builder)
    {
        builder.ToTable("Planos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Codigo).HasMaxLength(30).IsRequired();
        builder.HasIndex(p => p.Codigo).IsUnique();
        builder.Property(p => p.Nome).HasMaxLength(80).IsRequired();
        builder.Property(p => p.PrecoMensalBRL).HasPrecision(10, 2).IsRequired();
        builder.Property(p => p.LimiteCursosGratuitos).IsRequired();
    }
}

internal sealed class AssinaturaConfiguration : IEntityTypeConfiguration<Assinatura>
{
    public void Configure(EntityTypeBuilder<Assinatura> builder)
    {
        builder.ToTable("Assinaturas");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.PlanoCodigo).HasMaxLength(30).IsRequired();
        builder.Property(a => a.Status).HasMaxLength(20).IsRequired();
        builder.Property(a => a.StripeSubId).HasMaxLength(128);
        builder.HasIndex(a => a.UsuarioId);
        builder.HasIndex(a => a.StripeSubId).IsUnique().IsRequired(false);
    }
}

internal sealed class CertificadoConfiguration : IEntityTypeConfiguration<Certificado>
{
    public void Configure(EntityTypeBuilder<Certificado> builder)
    {
        builder.ToTable("Certificados");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.CodigoHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(c => c.UsuarioId);
        builder.HasIndex(c => c.CursoId);
        builder.HasIndex(c => c.CodigoHash).IsUnique();
    }
}

internal sealed class ComissaoConfiguration : IEntityTypeConfiguration<Comissao>
{
    public void Configure(EntityTypeBuilder<Comissao> builder)
    {
        builder.ToTable("Comissoes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Percentual).HasPrecision(5, 2).IsRequired();
        builder.Property(c => c.ValorVendaCents).IsRequired();
        builder.Property(c => c.ValorComissaoCents).IsRequired();
        builder.Property(c => c.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(c => c.VendedorId);
        builder.HasIndex(c => c.ListingId);
        builder.HasIndex(c => c.Status);
    }
}

internal sealed class ComissaoConfigConfiguration : IEntityTypeConfiguration<ComissaoConfig>
{
    public void Configure(EntityTypeBuilder<ComissaoConfig> builder)
    {
        builder.ToTable("ComissaoConfigs");
        builder.HasKey(c => c.Categoria);
        builder.Property(c => c.Percentual).HasPrecision(5, 2).IsRequired();
    }
}
