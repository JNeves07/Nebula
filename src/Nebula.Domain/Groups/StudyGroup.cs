using Nebula.Domain.Common;

namespace Nebula.Domain.Groups;

public enum StudyGroupMode
{
    Online = 1,
    InPerson = 2
}

/// <summary>Grupo de estudo com dono, capacidade e membros.</summary>
public sealed class StudyGroup : Entity
{
    private StudyGroup()
    {
    }

    private StudyGroup(
        Guid ownerId,
        string name,
        string subject,
        string description,
        int capacity,
        StudyGroupMode mode,
        DateTimeOffset? meetingAt,
        string? location)
    {
        OwnerId = ownerId;
        Name = name;
        Subject = subject;
        Description = description;
        Capacity = capacity;
        Mode = mode;
        MeetingAt = meetingAt;
        Location = location;
    }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Subject { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public int Capacity { get; private set; }

    public StudyGroupMode Mode { get; private set; }

    public DateTimeOffset? MeetingAt { get; private set; }

    public string? Location { get; private set; }

    public List<GroupMembership> Memberships { get; private set; } = new();

    public int MemberCount => Memberships.Count;

    public bool IsFull => Memberships.Count >= Capacity;

    public static StudyGroup Create(
        Guid ownerId,
        string name,
        string subject,
        string description,
        int capacity,
        StudyGroupMode mode,
        DateTimeOffset? meetingAt,
        string? location)
    {
        if (mode == StudyGroupMode.InPerson && string.IsNullOrWhiteSpace(location))
        {
            throw DomainException.Validation("location", "é obrigatório para grupos presenciais.");
        }

        var group = new StudyGroup(
            Guard.NotEmpty(ownerId, "ownerId"),
            Guard.NotBlank(name, "name", 3, 120),
            Guard.NotBlank(subject, "subject", 2, 80),
            Guard.NotBlank(description, "description", 10, 1000),
            Guard.InRange(capacity, "capacity", 2, 30),
            mode,
            meetingAt,
            mode == StudyGroupMode.InPerson ? Guard.NotBlank(location, "location", 3, 120) : location?.Trim());

        group.Memberships.Add(GroupMembership.Create(group.Id, ownerId));
        return group;
    }

    public GroupMembership Join(Guid accountId)
    {
        Guard.NotEmpty(accountId, "accountId");
        if (Memberships.Any(m => m.AccountId == accountId))
        {
            throw DomainException.Conflict("already_member", "Você já participa deste grupo.");
        }

        if (IsFull)
        {
            throw DomainException.Conflict("group_full", "O grupo está lotado.");
        }

        var membership = GroupMembership.Create(Id, accountId);
        Memberships.Add(membership);
        return membership;
    }

    public void Leave(Guid accountId)
    {
        if (accountId == OwnerId)
        {
            throw DomainException.Conflict("owner_cannot_leave", "O dono não pode sair do próprio grupo.");
        }

        var membership = Memberships.FirstOrDefault(m => m.AccountId == accountId);
        if (membership is null)
        {
            throw DomainException.NotFound("Participação", accountId);
        }

        Memberships.Remove(membership);
    }

    public void Update(string name, string description, int capacity, DateTimeOffset? meetingAt, string? location)
    {
        if (capacity < Memberships.Count)
        {
            throw DomainException.Validation("capacity", "não pode ser menor que o número de membros atual.");
        }

        Name = Guard.NotBlank(name, "name", 3, 120);
        Description = Guard.NotBlank(description, "description", 10, 1000);
        Capacity = Guard.InRange(capacity, "capacity", 2, 30);
        MeetingAt = meetingAt;
        Location = location?.Trim();
    }
}
