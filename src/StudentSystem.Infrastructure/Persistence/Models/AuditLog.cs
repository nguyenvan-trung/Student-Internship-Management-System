namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public required string Action { get; set; }
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
