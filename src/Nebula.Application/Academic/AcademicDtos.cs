namespace Nebula.Application.Academic;

public sealed record CreateCourseRequest(string Code, string Title, int Credits, Guid? ProfessorId);

public sealed record CourseResponse(
    Guid Id,
    string Code,
    string Title,
    int Credits,
    Guid? ProfessorId,
    bool IsActive);

public sealed record EnrollRequest(Guid CourseId);

public sealed record AssignGradeRequest(decimal Grade);

public sealed record EnrollmentResponse(
    Guid Id,
    Guid StudentId,
    Guid CourseId,
    string CourseCode,
    string CourseTitle,
    int Credits,
    string Status,
    decimal? Grade,
    DateTimeOffset? CompletedAt);

public sealed record AcademicSummary(int ActiveEnrollments, int CompletedEnrollments, decimal? WeightedAverage);
