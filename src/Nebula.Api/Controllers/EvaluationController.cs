using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Evaluation;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/evaluation")]
[Authorize]
public sealed class EvaluationController : ControllerBase
{
    private readonly EvaluationService _evaluation;
    private readonly ICurrentUser _current;

    public EvaluationController(EvaluationService evaluation, ICurrentUser current)
    {
        _evaluation = evaluation;
        _current = current;
    }

    [HttpPost("proposals")]
    public async Task<ActionResult<ProposalResponse>> CreateProposal(
        CreateProposalRequest request,
        CancellationToken ct) =>
        Ok(await _evaluation.CreateProposalAsync(_current.RequireId(), request, ct));

    [HttpGet("proposals/mine")]
    public async Task<ActionResult<IReadOnlyList<ProposalResponse>>> MyProposals(CancellationToken ct) =>
        Ok(await _evaluation.MyProposalsAsync(_current.RequireId(), ct));

    [HttpPost("proposals/{id:guid}/submit")]
    public async Task<ActionResult<ProposalResponse>> SubmitProposal(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.SubmitProposalAsync(_current.RequireId(), id, ct));

    [HttpPost("proposals/{id:guid}/advisor")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ProposalResponse>> AssignAdvisor(
        Guid id,
        AssignAdvisorRequest request,
        CancellationToken ct) =>
        Ok(await _evaluation.AssignAdvisorAsync(_current.RequireId(), _current.Role ?? string.Empty, id, request, ct));

    [HttpPost("proposals/{id:guid}/approve")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ProposalResponse>> ApproveProposal(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.DecideProposalAsync(_current.RequireId(), _current.Role ?? string.Empty, id, approve: true, ct));

    [HttpPost("proposals/{id:guid}/reject")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ProposalResponse>> RejectProposal(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.DecideProposalAsync(_current.RequireId(), _current.Role ?? string.Empty, id, approve: false, ct));

    [HttpPost("reports")]
    public async Task<ActionResult<ReportResponse>> CreateReport(
        CreateReportRequest request,
        CancellationToken ct) =>
        Ok(await _evaluation.CreateReportAsync(_current.RequireId(), request, ct));

    [HttpGet("reports/mine")]
    public async Task<ActionResult<IReadOnlyList<ReportResponse>>> MyReports(CancellationToken ct) =>
        Ok(await _evaluation.MyReportsAsync(_current.RequireId(), ct));

    [HttpGet("reports/{id:guid}")]
    public async Task<ActionResult<ReportResponse>> GetReport(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.GetReportAsync(_current.RequireId(), _current.Role ?? string.Empty, id, ct));

    [HttpPost("reports/{id:guid}/submit")]
    public async Task<ActionResult<ReportResponse>> SubmitReport(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.SubmitReportAsync(_current.RequireId(), id, ct));

    [HttpPost("reports/{id:guid}/review/start")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ReportResponse>> StartReview(Guid id, CancellationToken ct) =>
        Ok(await _evaluation.StartReviewAsync(_current.RequireId(), _current.Role ?? string.Empty, id, ct));

    [HttpPost("reports/{id:guid}/review/changes")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ReportResponse>> RequestChanges(
        Guid id,
        ReviewDecisionRequest request,
        CancellationToken ct) =>
        Ok(await _evaluation.RequestChangesAsync(_current.RequireId(), _current.Role ?? string.Empty, id, request, ct));

    [HttpPost("reports/{id:guid}/review/approve")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ReportResponse>> ApproveReport(
        Guid id,
        ReviewDecisionRequest? request,
        CancellationToken ct) =>
        Ok(await _evaluation.DecideReportAsync(_current.RequireId(), _current.Role ?? string.Empty, id, approve: true, request, ct));

    [HttpPost("reports/{id:guid}/review/reject")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<ReportResponse>> RejectReport(
        Guid id,
        ReviewDecisionRequest? request,
        CancellationToken ct) =>
        Ok(await _evaluation.DecideReportAsync(_current.RequireId(), _current.Role ?? string.Empty, id, approve: false, request, ct));

    [HttpPost("reports/{id:guid}/comments")]
    public async Task<ActionResult<CommentResponse>> AddComment(
        Guid id,
        AddCommentRequest request,
        CancellationToken ct) =>
        Ok(await _evaluation.AddCommentAsync(_current.RequireId(), _current.Role ?? string.Empty, id, request, ct));

    [HttpGet("audit")]
    [Authorize(Policy = "Coordinator")]
    public async Task<ActionResult<IReadOnlyList<AuditResponse>>> Audit(CancellationToken ct) =>
        Ok(await _evaluation.AuditAsync(_current.Role ?? string.Empty, ct));
}
