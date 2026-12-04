namespace Nebula.Application.Agenda;

public sealed record CreateTaskRequest(
    string Title,
    string? Notes,
    string Priority,
    string Category,
    DateTimeOffset? DueAt);

public sealed record UpdateTaskRequest(
    string Title,
    string? Notes,
    string Priority,
    string Category,
    DateTimeOffset? DueAt);

public sealed record TaskResponse(
    Guid Id,
    Guid OwnerId,
    string Title,
    string? Notes,
    string Priority,
    string Category,
    DateTimeOffset? DueAt,
    bool IsCompleted,
    DateTimeOffset? CompletedAt,
    bool IsOverdue,
    DateTimeOffset CreatedAt);

public sealed record AgendaStats(
    int Total,
    int Open,
    int Completed,
    int Overdue,
    int DueToday,
    IReadOnlyDictionary<string, int> ByPriority);
