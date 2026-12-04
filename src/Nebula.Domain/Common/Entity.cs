namespace Nebula.Domain.Common;

/// <summary>Base para entidades com identidade própria e carimbo de criação.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();

    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
}
