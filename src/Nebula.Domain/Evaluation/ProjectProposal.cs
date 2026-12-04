using Nebula.Domain.Common;

namespace Nebula.Domain.Evaluation;

/// <summary>Proposta de projeto submetida por um estudante a um orientador.</summary>
public sealed class ProjectProposal : Entity
{
    private ProjectProposal()
    {
    }

    private ProjectProposal(Guid studentId, string title, string summary)
    {
        StudentId = studentId;
        Title = title;
        Summary = summary;
    }

    public Guid StudentId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Summary { get; private set; } = string.Empty;

    public Guid? AdvisorId { get; private set; }

    public ProposalStatus Status { get; private set; } = ProposalStatus.Draft;

    public static ProjectProposal Create(Guid studentId, string title, string summary) =>
        new(
            Guard.NotEmpty(studentId, "studentId"),
            Guard.NotBlank(title, "title", 5, 140),
            Guard.NotBlank(summary, "summary", 30, 2000));

    public void Submit()
    {
        if (Status != ProposalStatus.Draft)
        {
            throw DomainException.Conflict("proposal_not_draft", "A proposta já foi submetida.");
        }

        Status = ProposalStatus.Submitted;
    }

    public void AssignAdvisor(Guid advisorId)
    {
        if (Status != ProposalStatus.Submitted)
        {
            throw DomainException.Conflict("proposal_not_submitted", "A proposta precisa estar submetida.");
        }

        AdvisorId = Guard.NotEmpty(advisorId, "advisorId");
    }

    public void Approve()
    {
        if (Status != ProposalStatus.Submitted)
        {
            throw DomainException.Conflict("proposal_not_submitted", "A proposta precisa estar submetida.");
        }

        Status = ProposalStatus.Approved;
    }

    public void Reject()
    {
        if (Status != ProposalStatus.Submitted)
        {
            throw DomainException.Conflict("proposal_not_submitted", "A proposta precisa estar submetida.");
        }

        Status = ProposalStatus.Rejected;
    }
}
