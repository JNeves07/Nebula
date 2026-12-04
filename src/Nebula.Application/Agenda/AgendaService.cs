using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Agenda;
using Nebula.Domain.Common;

namespace Nebula.Application.Agenda;

public sealed class AgendaService
{
    private readonly IApplicationDbContext _db;
    private readonly IClock _clock;

    public AgendaService(IApplicationDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<TaskResponse> CreateAsync(Guid ownerId, CreateTaskRequest request, CancellationToken ct = default)
    {
        var task = TaskItem.Create(
            ownerId,
            request.Title,
            ParsePriority(request.Priority),
            request.Category,
            request.DueAt,
            request.Notes);

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);
        return Map(task);
    }

    public async Task<IReadOnlyList<TaskResponse>> ListAsync(
        Guid ownerId,
        bool includeCompleted = false,
        CancellationToken ct = default)
    {
        var query = _db.Tasks.Where(t => t.OwnerId == ownerId);
        if (!includeCompleted)
        {
            query = query.Where(t => !t.IsCompleted);
        }

        var tasks = await query
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueAt ?? DateTimeOffset.MaxValue)
            .ToListAsync(ct);

        return tasks.Select(Map).ToList();
    }

    public async Task<TaskResponse> UpdateAsync(
        Guid ownerId,
        Guid taskId,
        UpdateTaskRequest request,
        CancellationToken ct = default)
    {
        var task = await LoadAsync(ownerId, taskId, ct);
        task.Update(
            request.Title,
            request.Notes,
            ParsePriority(request.Priority),
            request.Category,
            request.DueAt);

        await _db.SaveChangesAsync(ct);
        return Map(task);
    }

    public async Task<TaskResponse> CompleteAsync(Guid ownerId, Guid taskId, CancellationToken ct = default)
    {
        var task = await LoadAsync(ownerId, taskId, ct);
        task.Complete();
        await _db.SaveChangesAsync(ct);
        return Map(task);
    }

    public async Task<TaskResponse> ReopenAsync(Guid ownerId, Guid taskId, CancellationToken ct = default)
    {
        var task = await LoadAsync(ownerId, taskId, ct);
        task.Reopen();
        await _db.SaveChangesAsync(ct);
        return Map(task);
    }

    public async Task DeleteAsync(Guid ownerId, Guid taskId, CancellationToken ct = default)
    {
        var task = await LoadAsync(ownerId, taskId, ct);
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<AgendaStats> StatsAsync(Guid ownerId, CancellationToken ct = default)
    {
        var tasks = await _db.Tasks.Where(t => t.OwnerId == ownerId).ToListAsync(ct);
        var today = _clock.UtcNow.UtcDateTime.Date;

        var byPriority = Enum.GetValues<TaskPriority>()
            .ToDictionary(
                p => p.ToString(),
                p => tasks.Count(t => t.Priority == p && !t.IsCompleted));

        return new AgendaStats(
            tasks.Count,
            tasks.Count(t => !t.IsCompleted),
            tasks.Count(t => t.IsCompleted),
            tasks.Count(t => t.IsOverdue),
            tasks.Count(t => !t.IsCompleted && t.DueAt?.UtcDateTime.Date == today),
            byPriority);
    }

    private async Task<TaskItem> LoadAsync(Guid ownerId, Guid taskId, CancellationToken ct)
    {
        var task = await _db.Tasks.SingleOrDefaultAsync(t => t.Id == taskId, ct)
            ?? throw DomainException.NotFound("Tarefa", taskId);

        if (task.OwnerId != ownerId)
        {
            throw DomainException.Forbidden("Esta tarefa não pertence a você.");
        }

        return task;
    }

    private static TaskPriority ParsePriority(string? value)
    {
        if (!Enum.TryParse<TaskPriority>(value, ignoreCase: true, out var priority) || !Enum.IsDefined(priority))
        {
            throw DomainException.Validation("priority", "valor inválido.");
        }

        return priority;
    }

    private static TaskResponse Map(TaskItem task) =>
        new(
            task.Id,
            task.OwnerId,
            task.Title,
            task.Notes,
            task.Priority.ToString(),
            task.Category,
            task.DueAt,
            task.IsCompleted,
            task.CompletedAt,
            task.IsOverdue,
            task.CreatedAt);
}
