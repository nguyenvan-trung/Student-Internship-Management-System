namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class InternshipPeriod
{
    public Guid Id { get; set; }
    public Guid DepartmentId { get; set; }
    public required string Name { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public DateTime ApplicationDeadlineUtc { get; set; }
    public string? ParticipationConditions { get; set; }
    public InternshipPeriodStatus Status { get; set; }
}

public enum InternshipPeriodStatus
{
    Draft,
    Open,
    Closed
}
