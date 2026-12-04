using Nebula.Domain.Common;

namespace Nebula.Domain.Agenda;

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

/// <summary>Tarefa pessoal da agenda, com prioridade, prazo e categoria.</summary>
public sealed class TaskItem : Entity
{
    private TaskItem()
    {
    }

    private TaskItem(Guid ownerId, string title, string? notes, TaskPriority priority, string category, DateTimeOffset? dueAt)
    {
        OwnerId = ownerId;
        Title = title;
        Notes = notes;
        Priority = priority;
        Category = category;
        DueAt = dueAt;
    }

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Notes { get; private set; }

    public TaskPriority Priority { get; private set; }

    public string Category { get; private set; } = string.Empty;

    public DateTimeOffset? DueAt { get; private set; }

    public bool IsCompleted { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public bool IsOverdue => !IsCompleted && DueAt is not null && DueAt < DateTimeOffset.UtcNow;

    public static TaskItem Create(
        Guid ownerId,
        string title,
        TaskPriority priority,
        string category,
        DateTimeOffset? dueAt,
        string? notes) =>
        new(
            Guard.NotEmpty(ownerId, "ownerId"),
            Guard.NotBlank(title, "title", 3, 140),
            string.IsNullOrWhiteSpace(notes) ? null : Guard.NotBlank(notes, "notes", 1, 2000),
            priority,
            Guard.NotBlank(category, "category", 2, 60),
            dueAt);

    public void Update(string title, string? notes, TaskPriority priority, string category, DateTimeOffset? dueAt)
    {
        Title = Guard.NotBlank(title, "title", 3, 140);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : Guard.NotBlank(notes, "notes", 1, 2000);
        Priority = priority;
        Category = Guard.NotBlank(category, "category", 2, 60);
        DueAt = dueAt;
    }

    public void Complete()
    {
        if (IsCompleted)
        {
            throw DomainException.Conflict("task_completed", "A tarefa já está concluída.");
        }

        IsCompleted = true;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Reopen()
    {
        if (!IsCompleted)
        {
            throw DomainException.Conflict("task_open", "A tarefa já está aberta.");
        }

        IsCompleted = false;
        CompletedAt = null;
    }
}
