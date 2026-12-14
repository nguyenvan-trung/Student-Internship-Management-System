using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Progress;

namespace StudentSystem.Domain.Tests;

public sealed class ApplicationPlacementAndProgressTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Application_EmptyCoverLetter_CannotSubmit()
    {
        var app = Application.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "   ", Now);
        Assert.Throws<BusinessRuleException>(() => app.Submit(Now));
    }

    [Fact]
    public void Application_RejectWithoutReason_ThrowsBusinessRuleException()
    {
        var app = Application.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Cover", Now);
        app.Submit(Now);
        app.StartReview();

        Assert.Throws<BusinessRuleException>(() => app.Reject(Guid.NewGuid(), Now, ""));
        Assert.Throws<BusinessRuleException>(() => app.Reject(Guid.NewGuid(), Now, "   "));
    }

    [Fact]
    public void Application_CannotModifyOrWithdrawAfterAcceptedOrRejected()
    {
        var app = Application.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Cover", Now);
        app.Submit(Now);
        app.Accept(Guid.NewGuid(), Now);

        Assert.Throws<InvalidStateTransitionException>(() => app.UpdateDraft("New"));
        Assert.Throws<InvalidStateTransitionException>(() => app.Withdraw("Late"));
        Assert.Throws<InvalidStateTransitionException>(() => app.Reject(Guid.NewGuid(), Now, "Too late"));
    }

    [Fact]
    public void Placement_CancelReturnsReleaseSlotOnlyFromPendingConfirmation()
    {
        var p1 = Placement.CreatePendingConfirmation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        Assert.True(p1.Cancel("Student declined offer"));
        Assert.Equal(PlacementStatus.Cancelled, p1.Status);

        var p2 = Placement.CreatePendingConfirmation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        p2.Confirm(Now);
        Assert.False(p2.Cancel("Dropped mid-internship"));
        Assert.Equal(PlacementStatus.Cancelled, p2.Status);
    }

    [Fact]
    public void Placement_CompleteRequiresEvaluation_AndLocksFurtherTransitions()
    {
        var p = Placement.CreatePendingConfirmation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        Assert.Throws<InvalidStateTransitionException>(() => p.StartEvaluation());

        p.Confirm(Now);
        p.StartEvaluation();

        Assert.Throws<ConflictException>(() => p.Complete(hasEvaluation: false, Now));

        p.Complete(hasEvaluation: true, Now);
        Assert.Equal(PlacementStatus.Completed, p.Status);
        Assert.Throws<InvalidStateTransitionException>(() => p.Cancel("Cannot cancel completed"));
        Assert.Throws<InvalidStateTransitionException>(() => p.AssignSupervisor("Mentor", "mentor@co.vn"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(24.5)]
    public void ProgressEntry_InvalidHours_ThrowsBusinessRuleException(decimal invalidHours)
    {
        Assert.Throws<BusinessRuleException>(() =>
            ProgressEntry.Create(Guid.NewGuid(), new DateOnly(2027, 2, 1), "Worked on API", invalidHours, Now));
    }

    [Fact]
    public void ProgressEntry_CannotUpdateAfterFeedback()
    {
        var entry = ProgressEntry.Create(Guid.NewGuid(), new DateOnly(2027, 2, 1), "Worked on API", 8m, Now);
        entry.Update(new DateOnly(2027, 2, 2), "Updated work", 7.5m);
        entry.AddFeedback("Good job", Guid.NewGuid(), Now);

        Assert.Throws<ConflictException>(() => entry.Update(new DateOnly(2027, 2, 3), "Hack", 6m));
    }
}
