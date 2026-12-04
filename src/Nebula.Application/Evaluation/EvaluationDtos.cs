namespace Nebula.Application.Evaluation;

public sealed record CreateProposalRequest(string Title, string Summary);

public sealed record ProposalResponse(
    Guid Id,
    Guid StudentId,
    string Title,
    string Summary,
    Guid? AdvisorId,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record AssignAdvisorRequest(Guid AdvisorId);

public sealed record CreateReportRequest(Guid ProposalId, string Title, string Content);

public sealed record CommentResponse(
    Guid Id,
    Guid AuthorId,
    string Message,
    bool IsInternal,
    DateTimeOffset CreatedAt);

public sealed record ReportResponse(
    Guid Id,
    Guid ProposalId,
    Guid StudentId,
    string Title,
    string Content,
    string Status,
    int Attempt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? ReviewedAt,
    IReadOnlyList<CommentResponse> Comments);

public sealed record AddCommentRequest(string Message, bool IsInternal = false);

public sealed record ReviewDecisionRequest(string? Comment);

public sealed record AuditResponse(
    Guid Id,
    Guid ActorId,
    string Action,
    string EntityType,
    Guid EntityId,
    string? Details,
    DateTimeOffset CreatedAt);
