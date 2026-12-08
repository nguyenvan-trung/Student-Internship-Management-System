namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class ProgressFeedback
{
    public Guid Id { get; set; }
    public Guid ProgressEntryId { get; set; }
    public Guid AuthorId { get; set; }
    public required string Content { get; set; }
    public bool RequestsChanges { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
