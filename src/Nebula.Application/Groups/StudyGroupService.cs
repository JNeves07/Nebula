using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Common;
using Nebula.Domain.Groups;

namespace Nebula.Application.Groups;

public sealed class StudyGroupService
{
    private readonly IApplicationDbContext _db;

    public StudyGroupService(IApplicationDbContext db) => _db = db;

    public async Task<GroupResponse> CreateAsync(Guid ownerId, CreateGroupRequest request, CancellationToken ct = default)
    {
        if (!Enum.TryParse<StudyGroupMode>(request.Mode, ignoreCase: true, out var mode) || !Enum.IsDefined(mode))
        {
            throw DomainException.Validation("mode", "valor inválido.");
        }

        var group = StudyGroup.Create(
            ownerId,
            request.Name,
            request.Subject,
            request.Description,
            request.Capacity,
            mode,
            request.MeetingAt,
            request.Location);

        _db.StudyGroups.Add(group);
        await _db.SaveChangesAsync(ct);

        var owner = await _db.Accounts.SingleAsync(a => a.Id == ownerId, ct);
        return Map(group, owner, ownerId);
    }

    public async Task<IReadOnlyList<GroupResponse>> ListAsync(Guid actorId, GroupQuery query, CancellationToken ct = default)
    {
        IQueryable<StudyGroup> groups = _db.StudyGroups.Include(g => g.Memberships);

        if (!string.IsNullOrWhiteSpace(query.Subject))
        {
            var subject = query.Subject.Trim();
            groups = groups.Where(g => g.Subject == subject);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            groups = groups.Where(g => g.Name.Contains(term) || g.Description.Contains(term));
        }

        var items = await groups.OrderByDescending(g => g.CreatedAt).ToListAsync(ct);
        return await MapManyAsync(items, actorId, ct);
    }

    public async Task<IReadOnlyList<GroupResponse>> MineAsync(Guid actorId, CancellationToken ct = default)
    {
        var items = await _db.StudyGroups
            .Include(g => g.Memberships)
            .Where(g => g.Memberships.Any(m => m.AccountId == actorId))
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync(ct);

        return await MapManyAsync(items, actorId, ct);
    }

    public async Task<GroupResponse> GetAsync(Guid actorId, Guid groupId, CancellationToken ct = default)
    {
        var group = await _db.StudyGroups
            .Include(g => g.Memberships)
            .SingleOrDefaultAsync(g => g.Id == groupId, ct)
            ?? throw DomainException.NotFound("Grupo", groupId);

        var owner = await _db.Accounts.SingleAsync(a => a.Id == group.OwnerId, ct);
        return Map(group, owner, actorId);
    }

    public async Task<GroupResponse> JoinAsync(Guid actorId, Guid groupId, CancellationToken ct = default)
    {
        var group = await LoadAsync(groupId, ct);
        var membership = group.Join(actorId);
        _db.GroupMemberships.Add(membership);
        await _db.SaveChangesAsync(ct);

        var owner = await _db.Accounts.SingleAsync(a => a.Id == group.OwnerId, ct);
        return Map(group, owner, actorId);
    }

    public async Task<GroupResponse> LeaveAsync(Guid actorId, Guid groupId, CancellationToken ct = default)
    {
        var group = await LoadAsync(groupId, ct);
        group.Leave(actorId);
        await _db.SaveChangesAsync(ct);

        var owner = await _db.Accounts.SingleAsync(a => a.Id == group.OwnerId, ct);
        return Map(group, owner, actorId);
    }

    private async Task<StudyGroup> LoadAsync(Guid groupId, CancellationToken ct) =>
        await _db.StudyGroups
            .Include(g => g.Memberships)
            .SingleOrDefaultAsync(g => g.Id == groupId, ct)
        ?? throw DomainException.NotFound("Grupo", groupId);

    private async Task<IReadOnlyList<GroupResponse>> MapManyAsync(
        IReadOnlyList<StudyGroup> groups,
        Guid actorId,
        CancellationToken ct)
    {
        var ownerIds = groups.Select(g => g.OwnerId).Distinct().ToList();
        var owners = await _db.Accounts
            .Where(a => ownerIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);

        return groups
            .Select(g => Map(g, owners.GetValueOrDefault(g.OwnerId), actorId))
            .ToList();
    }

    private static GroupResponse Map(StudyGroup group, Domain.Identity.Account? owner, Guid actorId) =>
        new(
            group.Id,
            group.OwnerId,
            owner?.Name.Value ?? "Conta removida",
            group.Name,
            group.Subject,
            group.Description,
            group.Capacity,
            group.MemberCount,
            group.Mode.ToString(),
            group.MeetingAt,
            group.Location,
            group.Memberships.Any(m => m.AccountId == actorId),
            group.CreatedAt);
}
