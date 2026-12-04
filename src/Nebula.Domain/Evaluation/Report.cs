using Nebula.Domain.Common;

namespace Nebula.Domain.Evaluation;

/// <summary>
/// Relatório com fluxo de revisão: rascunho → submetido → em análise → aprovado /
/// ajustes solicitados / rejeitado. Limitado a três tentativas.
/// </summary>
public sealed class Report : Entity
{
    public const int MaxAttempts = 3;

    private Report()
    {
    }

    private Report(Guid proposalId, Guid studentId, string title, string content)
    {
        ProposalId = proposalId;
        StudentId = studentId;
        Title = title;
        Content = content;
    }

    public Guid ProposalId { get; private set; }

    public Guid StudentId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Content { get; private set; } = string.Empty;

    public ReportStatus Status { get; private set; } = ReportStatus.Draft;

    public int Attempt { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    public List<ReviewComment> Comments { get; private set; } = new();

    public static Report Create(Guid proposalId, Guid studentId, string title, string content) =>
        new(
            Guard.NotEmpty(proposalId, "proposalId"),
            Guard.NotEmpty(studentId, "studentId"),
            Guard.NotBlank(title, "title", 5, 140),
            Guard.NotBlank(content, "content", 50, 20000));

    public void Submit()
    {
        if (Status is not (ReportStatus.Draft or ReportStatus.ChangesRequested))
        {
            throw DomainException.Conflict("report_not_submittable", "O relatório não está em condição de envio.");
        }

        if (Attempt >= MaxAttempts)
        {
            Status = ReportStatus.Rejected;
            throw DomainException.Conflict("max_attempts", "Limite de tentativas atingido; relatório rejeitado.");
        }

        Attempt++;
        Status = ReportStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
    }

    public void StartReview()
    {
        if (Status != ReportStatus.Submitted)
        {
            throw DomainException.Conflict("report_not_submitted", "O relatório precisa estar submetido para entrar em análise.");
        }

        Status = ReportStatus.UnderReview;
    }

    public void RequestChanges(string comment)
    {
        EnsureUnderReview();
        Guard.NotBlank(comment, "comment", 5, 2000);
        Status = ReportStatus.ChangesRequested;
        ReviewedAt = DateTimeOffset.UtcNow;
    }

    public void Approve()
    {
        EnsureUnderReview();
        Status = ReportStatus.Approved;
        ReviewedAt = DateTimeOffset.UtcNow;
    }

    public void Reject()
    {
        EnsureUnderReview();
        Status = ReportStatus.Rejected;
        ReviewedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateContent(string title, string content)
    {
        if (Status is ReportStatus.Approved or ReportStatus.Rejected or ReportStatus.UnderReview)
        {
            throw DomainException.Conflict("report_locked", "O relatório não pode ser editado nesta etapa.");
        }

        Title = Guard.NotBlank(title, "title", 5, 140);
        Content = Guard.NotBlank(content, "content", 50, 20000);
    }

    private void EnsureUnderReview()
    {
        if (Status != ReportStatus.UnderReview)
        {
            throw DomainException.Conflict("report_not_under_review", "O relatório não está em análise.");
        }
    }
}
