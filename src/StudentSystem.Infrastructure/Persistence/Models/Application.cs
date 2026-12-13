namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class Application
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid OpportunityId { get; set; }
    public Guid PeriodId { get; set; }
    public string? CoverLetter { get; set; }
    public ApplicationStatus Status { get; set; }
    public int? SubmissionSlot { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? DecisionReason { get; set; }
    public uint RowVersion { get; private set; }
}

public enum ApplicationStatus
{
    Draft,
    Submitted,
    UnderReview,
    Accepted,
    Rejected,
    Withdrawn
}
