using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Common;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Identity;

namespace Nebula.Application.Evaluation;

public sealed class EvaluationService
{
    private readonly IApplicationDbContext _db;

    public EvaluationService(IApplicationDbContext db) => _db = db;

    public async Task<ProposalResponse> CreateProposalAsync(
        Guid studentId,
        CreateProposalRequest request,
        CancellationToken ct = default)
    {
        var proposal = ProjectProposal.Create(studentId, request.Title, request.Summary);
        _db.ProjectProposals.Add(proposal);
        await _db.SaveChangesAsync(ct);
        return Map(proposal);
    }

    public async Task<IReadOnlyList<ProposalResponse>> MyProposalsAsync(Guid studentId, CancellationToken ct = default) =>
        await _db.ProjectProposals
            .Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProposalResponse(p.Id, p.StudentId, p.Title, p.Summary, p.AdvisorId, p.Status.ToString(), p.CreatedAt))
            .ToListAsync(ct);

    public async Task<ProposalResponse> SubmitProposalAsync(Guid actorId, Guid proposalId, CancellationToken ct = default)
    {
        var proposal = await LoadProposalAsync(proposalId, ct);
        if (proposal.StudentId != actorId)
        {
            throw DomainException.Forbidden("Apenas o autor pode submeter a proposta.");
        }

        proposal.Submit();
        await _db.SaveChangesAsync(ct);
        return Map(proposal);
    }

    public async Task<ProposalResponse> AssignAdvisorAsync(
        Guid actorId,
        string actorRole,
        Guid proposalId,
        AssignAdvisorRequest request,
        CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        var proposal = await LoadProposalAsync(proposalId, ct);

        var advisor = await _db.Accounts.SingleOrDefaultAsync(a => a.Id == request.AdvisorId, ct)
            ?? throw DomainException.NotFound("Orientador", request.AdvisorId);

        if (advisor.Role is not (AccountRole.Professor or AccountRole.Coordinator or AccountRole.Admin))
        {
            throw DomainException.Validation("advisorId", "a conta informada não é docente.");
        }

        proposal.AssignAdvisor(request.AdvisorId);
        Audit(actorId, "proposal.advisor_assigned", nameof(ProjectProposal), proposal.Id, $"Orientador: {advisor.Name.Value}");
        await _db.SaveChangesAsync(ct);
        return Map(proposal);
    }

    public async Task<ProposalResponse> DecideProposalAsync(
        Guid actorId,
        string actorRole,
        Guid proposalId,
        bool approve,
        CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        var proposal = await LoadProposalAsync(proposalId, ct);

        if (approve)
        {
            proposal.Approve();
        }
        else
        {
            proposal.Reject();
        }

        Audit(actorId, approve ? "proposal.approved" : "proposal.rejected", nameof(ProjectProposal), proposal.Id);
        await _db.SaveChangesAsync(ct);
        return Map(proposal);
    }

    public async Task<ReportResponse> CreateReportAsync(
        Guid actorId,
        CreateReportRequest request,
        CancellationToken ct = default)
    {
        var proposal = await LoadProposalAsync(request.ProposalId, ct);
        if (proposal.StudentId != actorId)
        {
            throw DomainException.Forbidden("Apenas o autor da proposta pode criar o relatório.");
        }

        if (proposal.Status != ProposalStatus.Approved)
        {
            throw DomainException.Conflict("proposal_not_approved", "A proposta precisa estar aprovada.");
        }

        var report = Report.Create(proposal.Id, actorId, request.Title, request.Content);
        _db.Reports.Add(report);
        await _db.SaveChangesAsync(ct);
        return Map(report, includeInternal: true);
    }

    public async Task<ReportResponse> SubmitReportAsync(Guid actorId, Guid reportId, CancellationToken ct = default)
    {
        var report = await LoadReportAsync(reportId, ct);
        if (report.StudentId != actorId)
        {
            throw DomainException.Forbidden("Apenas o autor pode submeter o relatório.");
        }

        report.Submit();
        Audit(actorId, "report.submitted", nameof(Report), report.Id, $"Tentativa {report.Attempt}");
        await _db.SaveChangesAsync(ct);
        return Map(report, includeInternal: true);
    }

    public async Task<ReportResponse> StartReviewAsync(
        Guid actorId,
        string actorRole,
        Guid reportId,
        CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        var report = await LoadReportAsync(reportId, ct);
        report.StartReview();
        Audit(actorId, "report.review_started", nameof(Report), report.Id);
        await _db.SaveChangesAsync(ct);
        return Map(report, includeInternal: true);
    }

    public async Task<ReportResponse> RequestChangesAsync(
        Guid actorId,
        string actorRole,
        Guid reportId,
        ReviewDecisionRequest request,
        CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        var report = await LoadReportAsync(reportId, ct);
        report.RequestChanges(request.Comment ?? string.Empty);

        var comment = ReviewComment.Create(report.Id, actorId, request.Comment!, isInternal: false);
        _db.ReviewComments.Add(comment);
        report.Comments.Add(comment);

        Audit(actorId, "report.changes_requested", nameof(Report), report.Id, request.Comment);
        await _db.SaveChangesAsync(ct);
        return Map(report, includeInternal: true);
    }

    public async Task<ReportResponse> DecideReportAsync(
        Guid actorId,
        string actorRole,
        Guid reportId,
        bool approve,
        ReviewDecisionRequest? request,
        CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        var report = await LoadReportAsync(reportId, ct);

        if (approve)
        {
            report.Approve();
        }
        else
        {
            report.Reject();
        }

        if (!string.IsNullOrWhiteSpace(request?.Comment))
        {
            var comment = ReviewComment.Create(report.Id, actorId, request.Comment, isInternal: false);
            _db.ReviewComments.Add(comment);
            report.Comments.Add(comment);
        }

        Audit(actorId, approve ? "report.approved" : "report.rejected", nameof(Report), report.Id, request?.Comment);
        await _db.SaveChangesAsync(ct);
        return Map(report, includeInternal: true);
    }

    public async Task<CommentResponse> AddCommentAsync(
        Guid actorId,
        string actorRole,
        Guid reportId,
        AddCommentRequest request,
        CancellationToken ct = default)
    {
        var report = await LoadReportAsync(reportId, ct);
        var staff = IsStaff(actorRole);
        if (!staff && report.StudentId != actorId)
        {
            throw DomainException.Forbidden("Você não participa deste relatório.");
        }

        var isInternal = staff && request.IsInternal;
        var comment = ReviewComment.Create(report.Id, actorId, request.Message, isInternal);
        _db.ReviewComments.Add(comment);
        await _db.SaveChangesAsync(ct);
        return Map(comment);
    }

    public async Task<ReportResponse> GetReportAsync(
        Guid actorId,
        string actorRole,
        Guid reportId,
        CancellationToken ct = default)
    {
        var report = await LoadReportAsync(reportId, ct);
        var staff = IsStaff(actorRole);
        if (!staff && report.StudentId != actorId)
        {
            throw DomainException.Forbidden("Você não participa deste relatório.");
        }

        return Map(report, includeInternal: staff);
    }

    public async Task<IReadOnlyList<ReportResponse>> MyReportsAsync(Guid studentId, CancellationToken ct = default)
    {
        var reports = await _db.Reports
            .Include(r => r.Comments)
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        return reports.Select(r => Map(r, includeInternal: false)).ToList();
    }

    public async Task<IReadOnlyList<AuditResponse>> AuditAsync(string actorRole, CancellationToken ct = default)
    {
        EnsureStaff(actorRole);
        return await _db.AuditEntries
            .OrderByDescending(a => a.CreatedAt)
            .Take(200)
            .Select(a => new AuditResponse(a.Id, a.ActorId, a.Action, a.EntityType, a.EntityId, a.Details, a.CreatedAt))
            .ToListAsync(ct);
    }

    private async Task<ProjectProposal> LoadProposalAsync(Guid id, CancellationToken ct) =>
        await _db.ProjectProposals.SingleOrDefaultAsync(p => p.Id == id, ct)
        ?? throw DomainException.NotFound("Proposta", id);

    private async Task<Report> LoadReportAsync(Guid id, CancellationToken ct) =>
        await _db.Reports.Include(r => r.Comments).SingleOrDefaultAsync(r => r.Id == id, ct)
        ?? throw DomainException.NotFound("Relatório", id);

    private void Audit(Guid actorId, string action, string entityType, Guid entityId, string? details = null) =>
        _db.AuditEntries.Add(AuditEntry.Record(actorId, action, entityType, entityId, details));

    private static bool IsStaff(string role) =>
        role is nameof(AccountRole.Professor) or nameof(AccountRole.Coordinator) or nameof(AccountRole.Admin);

    private static void EnsureStaff(string role)
    {
        if (!IsStaff(role))
        {
            throw DomainException.Forbidden("Apenas docentes e coordenação podem executar esta ação.");
        }
    }

    private static ProposalResponse Map(ProjectProposal proposal) =>
        new(
            proposal.Id,
            proposal.StudentId,
            proposal.Title,
            proposal.Summary,
            proposal.AdvisorId,
            proposal.Status.ToString(),
            proposal.CreatedAt);

    private static ReportResponse Map(Report report, bool includeInternal) =>
        new(
            report.Id,
            report.ProposalId,
            report.StudentId,
            report.Title,
            report.Content,
            report.Status.ToString(),
            report.Attempt,
            report.SubmittedAt,
            report.ReviewedAt,
            report.Comments
                .Where(c => includeInternal || !c.IsInternal)
                .OrderBy(c => c.CreatedAt)
                .Select(Map)
                .ToList());

    private static CommentResponse Map(ReviewComment comment) =>
        new(comment.Id, comment.AuthorId, comment.Message, comment.IsInternal, comment.CreatedAt);
}
