using StudentSystem.Domain.Common;

namespace StudentSystem.Domain.Audit;

public sealed class AuditLog : Entity
{
    public Guid ActorId { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AuditLog() { }

    public static AuditLog Create(
        Guid actorId,
        string entityType,
        Guid entityId,
        string action,
        string? reason,
        DateTimeOffset createdAtUtc)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorId = actorId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            CreatedAtUtc = createdAtUtc
        };
    }
}
