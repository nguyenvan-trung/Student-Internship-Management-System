namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class ProgressEntry
{
    public Guid Id { get; set; }
    public Guid PlacementId { get; set; }
    public DateOnly WorkDate { get; set; }
    public required string WorkContent { get; set; }
    public required string Result { get; set; }
    public string? Difficulty { get; set; }
    public string? NextPlan { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
