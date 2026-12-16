using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.InternshipPeriods;

namespace StudentSystem.Domain.Opportunities;

public sealed class InternshipOpportunity : AggregateRoot
{
    public Guid PeriodId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Organization { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public string Field { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Requirements { get; private set; } = string.Empty;
    public int Quota { get; private set; }
    public int AcceptedCount { get; private set; }
    public InternshipOpportunityStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// Concurrency token (mapped to PostgreSQL xmin or explicit concurrency check).
    /// </summary>
    public uint Version { get; private set; }

    public int RemainingSlots => Math.Max(0, Quota - AcceptedCount);

    private InternshipOpportunity() { }

    public static InternshipOpportunity Create(
        Guid periodId,
        InternshipPeriodStatus periodStatus,
        string title,
        string organization,
        string location,
        string field,
        string description,
        string requirements,
        int quota,
        DateTimeOffset createdAtUtc,
        Guid? id = null,
        Guid? companyId = null)
    {
        if (periodStatus is not (InternshipPeriodStatus.Draft or InternshipPeriodStatus.Open))
            throw new ConflictException(
                "Chỉ có thể tạo vị trí thực tập trong kỳ đang ở trạng thái Draft hoặc Open.",
                "invalid_period_for_opportunity");

        ValidateFields(title, organization, quota);

        return new InternshipOpportunity
        {
            Id = id ?? Guid.NewGuid(),
            PeriodId = periodId,
            CompanyId = companyId,
            Title = title.Trim(),
            Organization = organization.Trim(),
            Location = location?.Trim() ?? string.Empty,
            Field = field?.Trim() ?? string.Empty,
            Description = description?.Trim() ?? string.Empty,
            Requirements = requirements?.Trim() ?? string.Empty,
            Quota = quota,
            AcceptedCount = 0,
            Status = InternshipOpportunityStatus.Draft,
            CreatedAtUtc = createdAtUtc,
            Version = 1
        };
    }

    public void Update(
        string title,
        string organization,
        string location,
        string field,
        string description,
        string requirements,
        int quota,
        InternshipPeriodStatus periodStatus,
        Guid? companyId = null)
    {
        if (periodStatus == InternshipPeriodStatus.Archived)
            throw new ConflictException("Không thể chỉnh sửa vị trí thuộc kỳ đã lưu trữ (Archived).", "period_archived");

        ValidateFields(title, organization, quota);

        if (quota < AcceptedCount)
            throw new ConflictException(
                $"Không thể giảm chỉ tiêu ({quota}) xuống thấp hơn số lượng đã chấp nhận ({AcceptedCount}).",
                "quota_below_accepted_count");

        if (companyId.HasValue)
            CompanyId = companyId;

        Title = title.Trim();
        Organization = organization.Trim();
        Location = location?.Trim() ?? string.Empty;
        Field = field?.Trim() ?? string.Empty;
        Description = description?.Trim() ?? string.Empty;
        Requirements = requirements?.Trim() ?? string.Empty;
        Quota = quota;

        if (Status == InternshipOpportunityStatus.Published && AcceptedCount >= Quota)
        {
            Status = InternshipOpportunityStatus.Closed;
        }
    }

    public void Publish(InternshipPeriod period, DateTimeOffset nowUtc)
    {
        if (Status == InternshipOpportunityStatus.Published)
            return;

        if (period.Status != InternshipPeriodStatus.Open)
            throw new InvalidStateTransitionException(
                "Chỉ có thể công bố hoặc mở lại vị trí khi kỳ thực tập đang ở trạng thái Open.",
                "period_not_open");

        if (nowUtc > period.ApplicationDeadlineUtc)
            throw new ConflictException(
                "Không thể công bố vị trí vì đã quá hạn nộp hồ sơ của kỳ thực tập.",
                "application_deadline_passed");

        if (AcceptedCount >= Quota)
            throw new ConflictException(
                "Không thể mở lại vị trí vì chỉ tiêu tiếp nhận đã đầy.",
                "opportunity_quota_exceeded");

        Status = InternshipOpportunityStatus.Published;
    }

    public void Close()
    {
        if (Status != InternshipOpportunityStatus.Published)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể đóng vị trí đang ở trạng thái Published (hiện tại: {Status}).",
                "invalid_opportunity_transition");

        Status = InternshipOpportunityStatus.Closed;
    }

    public void ForceCloseFromPeriod()
    {
        if (Status == InternshipOpportunityStatus.Published)
        {
            Status = InternshipOpportunityStatus.Closed;
        }
    }

    public void ReserveSlot()
    {
        if (AcceptedCount >= Quota)
            throw new ConflictException(
                "Vị trí thực tập đã hết chỉ tiêu tiếp nhận.",
                "opportunity_quota_exceeded");

        AcceptedCount++;
        Version++;

        if (AcceptedCount == Quota && Status == InternshipOpportunityStatus.Published)
        {
            Status = InternshipOpportunityStatus.Closed;
        }
    }

    public void ReleaseSlot()
    {
        if (AcceptedCount <= 0)
            return;

        AcceptedCount--;
        Version++;
    }

    private static void ValidateFields(string title, string organization, int quota)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleException("Tiêu đề vị trí thực tập không được để trống.", "invalid_title");

        if (string.IsNullOrWhiteSpace(organization))
            throw new BusinessRuleException("Tên doanh nghiệp/đơn vị tiếp nhận không được để trống.", "invalid_organization");

        if (quota <= 0)
            throw new BusinessRuleException("Chỉ tiêu tiếp nhận (Quota) phải lớn hơn 0.", "invalid_quota");
    }
}
