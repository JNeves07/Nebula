using Nebula.Domain.Common;

namespace Nebula.Domain.Evaluation;

public sealed class ReviewComment : Entity
{
    private ReviewComment()
    {
    }

    private ReviewComment(Guid reportId, Guid authorId, string message, bool isInternal)
    {
        ReportId = reportId;
        AuthorId = authorId;
        Message = message;
        IsInternal = isInternal;
    }

    public Guid ReportId { get; private set; }

    public Guid AuthorId { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public bool IsInternal { get; private set; }

    public static ReviewComment Create(Guid reportId, Guid authorId, string message, bool isInternal = false) =>
        new(
            Guard.NotEmpty(reportId, "reportId"),
            Guard.NotEmpty(authorId, "authorId"),
            Guard.NotBlank(message, "message", 3, 2000),
            isInternal);
}
