using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Evaluations;

namespace StudentSystem.Domain.Tests;

public sealed class EvaluationScoresTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(8.5, 8.0, 9.0, 8.35, EvaluationOutcome.Pass)]
    [InlineData(5.0, 5.0, 5.0, 5.00, EvaluationOutcome.Pass)]
    [InlineData(10.0, 10.0, 10.0, 10.00, EvaluationOutcome.Pass)]
    [InlineData(4.9, 5.0, 5.0, 4.97, EvaluationOutcome.Fail)]
    [InlineData(0.0, 0.0, 0.0, 0.00, EvaluationOutcome.Fail)]
    [InlineData(7.25, 6.75, 8.25, 7.20, EvaluationOutcome.Pass)]
    public void EvaluationScores_CalculatesTotalScoreAndOutcomeAccurately(
        decimal attitude, decimal technical, decimal reporting, decimal expectedTotal, EvaluationOutcome expectedOutcome)
    {
        var scores = new EvaluationScores(attitude, technical, reporting);
        Assert.Equal(expectedTotal, scores.TotalScore);
        Assert.Equal(expectedOutcome, scores.Outcome);
    }

    [Theory]
    [InlineData(-0.1, 5.0, 5.0)]
    [InlineData(5.0, 10.1, 5.0)]
    [InlineData(5.0, 5.0, -1.0)]
    [InlineData(11.0, 5.0, 5.0)]
    public void EvaluationScores_OutOfRange_ThrowsBusinessRuleException(decimal a, decimal t, decimal r)
    {
        Assert.Throws<BusinessRuleException>(() => new EvaluationScores(a, t, r));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Quá ngắn")]
    [InlineData("123456789")]
    public void Evaluation_ShortComments_ThrowsBusinessRuleException(string shortComment)
    {
        var scores = new EvaluationScores(8m, 8m, 8m);
        Assert.Throws<BusinessRuleException>(() =>
            Evaluation.Create(Guid.NewGuid(), Guid.NewGuid(), scores, shortComment, Now));
    }
}
