using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Academic;
using Nebula.Domain.Agenda;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Groups;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Infrastructure.Persistence;

/// <summary>Popula um ambiente de demonstração idempotente com os seis contextos.</summary>
public static class DbSeeder
{
    public const string DemoPassword = "Nebula@123";

    public static async Task SeedAsync(NebulaDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        if (await db.Accounts.AnyAsync(ct))
        {
            return;
        }

        var admin = Account.Create("admin@nebula.dev", "Admin Nebula", hasher.Hash(DemoPassword), AccountRole.Admin);
        var coordinator = Account.Create("coordenacao@nebula.dev", "Coordenação Nebula", hasher.Hash(DemoPassword), AccountRole.Coordinator);
        var professor = Account.Create("professor@nebula.dev", "Helena Prado", hasher.Hash(DemoPassword), AccountRole.Professor);
        var student = Account.Create("aluno@nebula.dev", "João Marcelo", hasher.Hash(DemoPassword), AccountRole.Student);
        var student2 = Account.Create("aluna@nebula.dev", "Marina Costa", hasher.Hash(DemoPassword), AccountRole.Student);
        db.Accounts.AddRange(admin, coordinator, professor, student, student2);

        var dataStructures = Course.Create("NEB101", "Estruturas de Dados", 6, professor.Id);
        var databases = Course.Create("NEB102", "Banco de Dados", 4, professor.Id);
        var engineering = Course.Create("NEB103", "Engenharia de Software", 5, professor.Id);
        db.Courses.AddRange(dataStructures, databases, engineering);

        var firstEnrollment = Enrollment.Create(student.Id, dataStructures.Id);
        firstEnrollment.AssignGrade(9.1m);
        firstEnrollment.Complete();

        var secondEnrollment = Enrollment.Create(student.Id, databases.Id);
        secondEnrollment.AssignGrade(8.4m);

        var thirdEnrollment = Enrollment.Create(student2.Id, dataStructures.Id);
        db.Enrollments.AddRange(firstEnrollment, secondEnrollment, thirdEnrollment);

        db.Listings.AddRange(
            Listing.Create(
                student.Id,
                "Cálculo Volume 1 — Stewart",
                "Livro em bom estado, sem rasuras nas páginas de exercícios. Ideal para Cálculo I.",
                ListingKind.Sale,
                ListingCondition.Good,
                45m,
                "Matemática"),
            Listing.Create(
                student2.Id,
                "Kit de prototipagem Arduino",
                "Doação de kit com placa, jumpers e sensores para quem está começando em IoT.",
                ListingKind.Donation,
                ListingCondition.LikeNew,
                null,
                "Eletrônica"));

        var group = StudyGroup.Create(
            student.Id,
            "Estruturas em Foco",
            "Estruturas de Dados",
            "Encontros semanais para resolver listas e revisar complexidade de algoritmos.",
            8,
            StudyGroupMode.InPerson,
            DateTimeOffset.UtcNow.AddDays(2),
            "Bloco B, sala 12");
        group.Join(student2.Id);
        db.StudyGroups.Add(group);

        var proposal = ProjectProposal.Create(
            student.Id,
            "Observatório de permanência estudantil",
            "Painel que cruza dados acadêmicos e financeiros para identificar risco de evasão e sugerir ações de acolhimento.");
        proposal.Submit();
        proposal.AssignAdvisor(professor.Id);
        proposal.Approve();

        var report = Report.Create(
            proposal.Id,
            student.Id,
            "Relatório parcial — Observatório de permanência",
            "Este relatório descreve a arquitetura inicial do observatório, as fontes de dados mapeadas, o modelo de risco proposto e os próximos passos de validação com a coordenação do curso.");
        report.Submit();
        report.StartReview();
        db.Reports.Add(report);

        db.AuditEntries.AddRange(
            AuditEntry.Record(student.Id, "proposal.submitted", nameof(ProjectProposal), proposal.Id),
            AuditEntry.Record(professor.Id, "proposal.approved", nameof(ProjectProposal), proposal.Id, "Orientador designado."),
            AuditEntry.Record(student.Id, "report.submitted", nameof(Report), report.Id, "Tentativa 1"),
            AuditEntry.Record(professor.Id, "report.review_started", nameof(Report), report.Id));

        db.Tasks.AddRange(
            TaskItem.Create(
                student.Id,
                "Revisar complexidade do trabalho final",
                TaskPriority.High,
                "Estudos",
                DateTimeOffset.UtcNow.AddDays(1),
                "Focar em notação Big-O e casos de pior caso."),
            TaskItem.Create(
                student.Id,
                "Publicar anúncio do livro de Cálculo",
                TaskPriority.Medium,
                "Marketplace",
                DateTimeOffset.UtcNow.AddDays(3),
                null),
            TaskItem.Create(
                student.Id,
                "Preparar apresentação do grupo de estudos",
                TaskPriority.Critical,
                "Projetos",
                DateTimeOffset.UtcNow.AddHours(6),
                "Levar exemplos de árvores balanceadas."));

        await db.SaveChangesAsync(ct);
    }
}
