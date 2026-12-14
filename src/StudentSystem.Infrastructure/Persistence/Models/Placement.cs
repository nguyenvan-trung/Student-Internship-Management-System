namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class Placement
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public string? SupervisorName { get; set; }
    public string? SupervisorEmail { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public PlacementStatus Status { get; set; }
}

public enum PlacementStatus
{
    InProgress,
    AwaitingEvaluation,
    Completed
}
