using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Users;

namespace StudentSystem.Domain.Evaluations;

public sealed class Evaluation : AggregateRoot
{
    public Guid PlacementId { get; private set; }
    public Guid EvaluatorId { get; private set; }
    public UserRole EvaluatorRole { get; private set; }
    public decimal AttitudeScore { get; private set; }
    public decimal TechnicalScore { get; private set; }
    public decimal ReportingScore { get; private set; }
    public decimal TotalScore { get; private set; }
    public EvaluationOutcome Outcome { get; private set; }
    public string Comments { get; private set; } = string.Empty;
    public DateTimeOffset EvaluatedAtUtc { get; private set; }

    private Evaluation() { }

    public static Evaluation Create(
        Guid placementId,
        Guid evaluatorId,
        EvaluationScores scores,
        string comments,
        DateTimeOffset evaluatedAtUtc,
        UserRole evaluatorRole = UserRole.InternshipCoordinator)
    {
        ValidateComments(comments);

        return new Evaluation
        {
            Id = Guid.NewGuid(),
            PlacementId = placementId,
            EvaluatorId = evaluatorId,
            EvaluatorRole = evaluatorRole,
            AttitudeScore = scores.AttitudeScore,
            TechnicalScore = scores.TechnicalScore,
            ReportingScore = scores.ReportingScore,
            TotalScore = scores.TotalScore,
            Outcome = scores.Outcome,
            Comments = comments.Trim(),
            EvaluatedAtUtc = evaluatedAtUtc
        };
    }

    public void Update(
        Guid evaluatorId,
        EvaluationScores scores,
        string comments,
        DateTimeOffset evaluatedAtUtc,
        UserRole evaluatorRole = UserRole.InternshipCoordinator)
    {
        ValidateComments(comments);

        EvaluatorId = evaluatorId;
        EvaluatorRole = evaluatorRole;
        AttitudeScore = scores.AttitudeScore;
        TechnicalScore = scores.TechnicalScore;
        ReportingScore = scores.ReportingScore;
        TotalScore = scores.TotalScore;
        Outcome = scores.Outcome;
        Comments = comments.Trim();
        EvaluatedAtUtc = evaluatedAtUtc;
    }

    private static void ValidateComments(string comments)
    {
        if (string.IsNullOrWhiteSpace(comments) || comments.Trim().Length < 10)
            throw new BusinessRuleException(
                "Nhận xét tổng kết (Comments) bắt buộc và phải có tối thiểu 10 ký tự.",
                "invalid_evaluation_comments");
    }
}
