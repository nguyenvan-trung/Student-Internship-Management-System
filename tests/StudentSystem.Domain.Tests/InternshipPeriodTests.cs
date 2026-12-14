using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.InternshipPeriods;

namespace StudentSystem.Domain.Tests;

public sealed class InternshipPeriodTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static InternshipPeriod CreateDraftPeriod() =>
        InternshipPeriod.Create(
            "Kỳ Xuân 2027",
            new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30)),
            maxApplicationsPerStudent: 3,
            createdAtUtc: Now);

    [Fact]
    public void Create_WithInvalidDateRange_ThrowsBusinessRuleException()
    {
        Assert.Throws<BusinessRuleException>(() =>
            new PeriodDateRange(Now.AddDays(10), Now.AddDays(5), Now.AddDays(3)));

        Assert.Throws<BusinessRuleException>(() =>
            new PeriodDateRange(Now, Now.AddDays(30), Now.AddDays(31)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ThrowsBusinessRuleException(string invalidName)
    {
        var range = new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30));
        Assert.Throws<BusinessRuleException>(() => InternshipPeriod.Create(invalidName, range, 3, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithInvalidMaxApplications_ThrowsBusinessRuleException(int invalidMax)
    {
        var range = new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30));
        Assert.Throws<BusinessRuleException>(() => InternshipPeriod.Create("Kỳ Test", range, invalidMax, Now));
    }

    [Fact]
    public void StateMachine_ValidLifecycle_DraftToOpenToClosedToArchived()
    {
        var period = CreateDraftPeriod();
        Assert.Equal(InternshipPeriodStatus.Draft, period.Status);

        period.Open();
        Assert.Equal(InternshipPeriodStatus.Open, period.Status);

        period.ExtendDeadline(Now.AddDays(40));
        Assert.Equal(Now.AddDays(40), period.ApplicationDeadlineUtc);

        period.Close();
        Assert.Equal(InternshipPeriodStatus.Closed, period.Status);

        period.Archive(hasPendingApplications: false, hasActivePlacements: false);
        Assert.Equal(InternshipPeriodStatus.Archived, period.Status);
    }

    [Fact]
    public void StateMachine_InvalidTransitions_ThrowInvalidStateTransitionException()
    {
        var draft = CreateDraftPeriod();
        Assert.Throws<InvalidStateTransitionException>(() => draft.Close());
        Assert.Throws<InvalidStateTransitionException>(() => draft.Archive(false, false));
        Assert.Throws<InvalidStateTransitionException>(() => draft.ExtendDeadline(Now.AddDays(40)));

        draft.Open();
        Assert.Throws<InvalidStateTransitionException>(() => draft.Open());
        Assert.Throws<InvalidStateTransitionException>(() => draft.Archive(false, false));
        Assert.Throws<InvalidStateTransitionException>(() =>
            draft.Update("Sửa khi Open", new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30)), 3));

        draft.Close();
        Assert.Throws<InvalidStateTransitionException>(() => draft.Open());
        Assert.Throws<InvalidStateTransitionException>(() => draft.Close());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Archive_WithPendingAppsOrActivePlacements_ThrowsConflictException(bool pendingApps, bool activePlacements)
    {
        var period = CreateDraftPeriod();
        period.Open();
        period.Close();

        Assert.Throws<ConflictException>(() => period.Archive(pendingApps, activePlacements));
    }

    [Fact]
    public void ExtendDeadline_EarlierOrPastEndDate_ThrowsBusinessRuleException()
    {
        var period = CreateDraftPeriod();
        period.Open();

        Assert.Throws<BusinessRuleException>(() => period.ExtendDeadline(Now.AddDays(25)));
        Assert.Throws<BusinessRuleException>(() => period.ExtendDeadline(Now.AddDays(95)));
    }
}
