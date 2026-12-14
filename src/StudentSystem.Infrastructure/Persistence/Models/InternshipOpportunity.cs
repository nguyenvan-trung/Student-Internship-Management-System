namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class InternshipOpportunity
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public Guid OrganizationId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public string? Requirements { get; set; }
    public string? Location { get; set; }
    public string? Field { get; set; }
    public int Quota { get; set; }
    public int AcceptedCount { get; set; }
    public InternshipOpportunityStatus Status { get; set; }
    public uint RowVersion { get; private set; }
}

public enum InternshipOpportunityStatus
{
    Draft,
    Open,
    Closed
}
