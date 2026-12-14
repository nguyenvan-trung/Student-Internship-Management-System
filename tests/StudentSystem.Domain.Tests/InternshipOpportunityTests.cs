using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;

namespace StudentSystem.Domain.Tests;

public sealed class InternshipOpportunityTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static InternshipPeriod CreateOpenPeriod()
    {
        var p = InternshipPeriod.Create("Kỳ 2027", new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30)), 3, Now);
        p.Open();
        return p;
    }

    [Theory]
    [InlineData(InternshipPeriodStatus.Closed)]
    [InlineData(InternshipPeriodStatus.Archived)]
    public void Create_InClosedOrArchivedPeriod_ThrowsConflictException(InternshipPeriodStatus invalidStatus)
    {
        Assert.Throws<ConflictException>(() =>
            InternshipOpportunity.Create(Guid.NewGuid(), invalidStatus, "Title", "Org", "HN", "IT", "Desc", "Req", 2, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithNonPositiveQuota_ThrowsBusinessRuleException(int invalidQuota)
    {
        Assert.Throws<BusinessRuleException>(() =>
            InternshipOpportunity.Create(Guid.NewGuid(), InternshipPeriodStatus.Open, "Title", "Org", "HN", "IT", "Desc", "Req", invalidQuota, Now));
    }

    [Fact]
    public void ReserveSlot_AutoClosesWhenQuotaReached_AndThrowsWhenFull()
    {
        var period = CreateOpenPeriod();
        var opp = InternshipOpportunity.Create(period.Id, period.Status, "Intern", "FPT", "HN", "IT", "D", "R", quota: 2, Now);
        opp.Publish(period, Now);

        opp.ReserveSlot();
        Assert.Equal(1, opp.AcceptedCount);
        Assert.Equal(1, opp.RemainingSlots);
        Assert.Equal(InternshipOpportunityStatus.Published, opp.Status);

        opp.ReserveSlot();
        Assert.Equal(2, opp.AcceptedCount);
        Assert.Equal(0, opp.RemainingSlots);
        Assert.Equal(InternshipOpportunityStatus.Closed, opp.Status);

        Assert.Throws<ConflictException>(() => opp.ReserveSlot());

        // Release slot and reopen
        opp.ReleaseSlot();
        Assert.Equal(1, opp.AcceptedCount);
        opp.Publish(period, Now);
        Assert.Equal(InternshipOpportunityStatus.Published, opp.Status);
    }

    [Fact]
    public void Update_QuotaBelowAcceptedCount_ThrowsConflictException()
    {
        var period = CreateOpenPeriod();
        var opp = InternshipOpportunity.Create(period.Id, period.Status, "Intern", "FPT", "HN", "IT", "D", "R", quota: 3, Now);
        opp.Publish(period, Now);
        opp.ReserveSlot();
        opp.ReserveSlot();

        Assert.Throws<ConflictException>(() =>
            opp.Update("Intern", "FPT", "HN", "IT", "D", "R", quota: 1, period.Status));
    }

    [Fact]
    public void Publish_WhenPeriodNotOpenOrPastDeadline_Throws()
    {
        var draftPeriod = InternshipPeriod.Create("Draft", new PeriodDateRange(Now, Now.AddDays(90), Now.AddDays(30)), 3, Now);
        var opp = InternshipOpportunity.Create(draftPeriod.Id, draftPeriod.Status, "Intern", "FPT", "HN", "IT", "D", "R", quota: 2, Now);

        Assert.Throws<InvalidStateTransitionException>(() => opp.Publish(draftPeriod, Now));

        draftPeriod.Open();
        Assert.Throws<ConflictException>(() => opp.Publish(draftPeriod, Now.AddDays(31)));
    }
}
