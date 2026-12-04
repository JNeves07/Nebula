using Nebula.Domain.Common;
using Nebula.Domain.Evaluation;

namespace Nebula.Tests.Domain;

public sealed class EvaluationTests
{
    private static Report NewReport() =>
        Report.Create(Guid.NewGuid(), Guid.NewGuid(), "Relatório de pesquisa", new string('c', 80));

    [Fact]
    public void Fluxo_feliz_de_aprovacao()
    {
        var report = NewReport();
        report.Submit();
        report.StartReview();
        report.Approve();

        Assert.Equal(ReportStatus.Approved, report.Status);
        Assert.Equal(1, report.Attempt);
        Assert.NotNull(report.ReviewedAt);
    }

    [Fact]
    public void Ajustes_permitem_novo_envio()
    {
        var report = NewReport();
        report.Submit();
        report.StartReview();
        report.RequestChanges("Detalhar a metodologia.");

        Assert.Equal(ReportStatus.ChangesRequested, report.Status);

        report.Submit();
        Assert.Equal(2, report.Attempt);
        Assert.Equal(ReportStatus.Submitted, report.Status);
    }

    [Fact]
    public void Limite_de_tentativas_rejeita_relatorio()
    {
        var report = NewReport();
        for (var attempt = 0; attempt < Report.MaxAttempts; attempt++)
        {
            report.Submit();
            report.StartReview();
            report.RequestChanges("Ajustar e reenviar.");
        }

        Assert.Throws<DomainException>(() => report.Submit());
        Assert.Equal(ReportStatus.Rejected, report.Status);
    }

    [Fact]
    public void Nao_permite_pular_etapas()
    {
        var report = NewReport();
        Assert.Throws<DomainException>(() => report.Approve());
        Assert.Throws<DomainException>(() => report.StartReview());
    }

    [Fact]
    public void Relatorio_aprovado_nao_pode_ser_editado()
    {
        var report = NewReport();
        report.Submit();
        report.StartReview();
        report.Approve();

        Assert.Throws<DomainException>(() => report.UpdateContent("Outro título", new string('d', 80)));
    }

    [Fact]
    public void Proposta_segue_ciclo_de_vida()
    {
        var proposal = ProjectProposal.Create(Guid.NewGuid(), "Projeto de extensão", new string('e', 60));
        proposal.Submit();
        proposal.AssignAdvisor(Guid.NewGuid());
        proposal.Approve();

        Assert.Equal(ProposalStatus.Approved, proposal.Status);
        Assert.NotNull(proposal.AdvisorId);
    }
}
