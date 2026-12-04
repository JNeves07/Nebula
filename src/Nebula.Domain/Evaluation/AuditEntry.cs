using Nebula.Domain.Common;

namespace Nebula.Domain.Evaluation;

/// <summary>Trilha de auditoria imutável das decisões de avaliação.</summary>
public sealed class AuditEntry : Entity
{
    private AuditEntry()
    {
    }

    private AuditEntry(Guid actorId, string action, string entityType, Guid entityId, string? details)
    {
        ActorId = actorId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Details = details;
    }

    public Guid ActorId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string EntityType { get; private set; } = string.Empty;

    public Guid EntityId { get; private set; }

    public string? Details { get; private set; }

    public static AuditEntry Record(Guid actorId, string action, string entityType, Guid entityId, string? details = null) =>
        new(
            actorId,
            Guard.NotBlank(action, "action", 3, 80),
            Guard.NotBlank(entityType, "entityType", 3, 80),
            Guard.NotEmpty(entityId, "entityId"),
            details?.Trim());
}
