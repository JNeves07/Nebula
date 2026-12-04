namespace Nebula.Application.Groups;

public sealed record CreateGroupRequest(
    string Name,
    string Subject,
    string Description,
    int Capacity,
    string Mode,
    DateTimeOffset? MeetingAt,
    string? Location);

public sealed record GroupResponse(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    string Name,
    string Subject,
    string Description,
    int Capacity,
    int MemberCount,
    string Mode,
    DateTimeOffset? MeetingAt,
    string? Location,
    bool IsMember,
    DateTimeOffset CreatedAt);

public sealed record GroupQuery(string? Subject = null, string? Search = null);
