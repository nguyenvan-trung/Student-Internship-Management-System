using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Evaluations;

public sealed record EvaluationScores
{
    public decimal AttitudeScore { get; }
    public decimal TechnicalScore { get; }
    public decimal ReportingScore { get; }
    public decimal TotalScore { get; }
    public EvaluationOutcome Outcome { get; }

    public EvaluationScores(decimal attitudeScore, decimal technicalScore, decimal reportingScore)
    {
        ValidateScore(attitudeScore, "AttitudeScore");
        ValidateScore(technicalScore, "TechnicalScore");
        ValidateScore(reportingScore, "ReportingScore");

        AttitudeScore = attitudeScore;
        TechnicalScore = technicalScore;
        ReportingScore = reportingScore;

        // Formula from doc/01-business-requirements.md section 6:
        // TotalScore = round(0.3 * Attitude + 0.5 * Technical + 0.2 * Reporting, 2)
        TotalScore = Math.Round(
            0.3m * attitudeScore + 0.5m * technicalScore + 0.2m * reportingScore,
            2,
            MidpointRounding.AwayFromZero);

        Outcome = TotalScore >= 5.0m ? EvaluationOutcome.Pass : EvaluationOutcome.Fail;
    }

    private static void ValidateScore(decimal score, string name)
    {
        if (score < 0.0m || score > 10.0m)
            throw new BusinessRuleException(
                $"Điểm tiêu chí {name} phải nằm trong đoạn [0.0, 10.0].",
                "invalid_evaluation_score");
    }
}
