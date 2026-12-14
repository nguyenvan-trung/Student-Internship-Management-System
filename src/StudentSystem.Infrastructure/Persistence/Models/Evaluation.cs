namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class Evaluation
{
    public Guid Id { get; set; }
    public Guid PlacementId { get; set; }
    public Guid EvaluatorId { get; set; }
    public int WorkCompletionScore { get; set; }
    public int ResultQualityScore { get; set; }
    public int ProfessionalismScore { get; set; }
    public int CollaborationScore { get; set; }
    public int TotalScore { get; private set; }
    public required string Summary { get; set; }
    public Guid? FinalizedById { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }
}
