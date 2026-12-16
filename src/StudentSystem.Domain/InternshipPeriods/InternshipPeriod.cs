using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.InternshipPeriods;

public sealed class InternshipPeriod : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset StartDateUtc { get; private set; }
    public DateTimeOffset EndDateUtc { get; private set; }
    public DateTimeOffset ApplicationDeadlineUtc { get; private set; }
    public DateTimeOffset? FinalReportDeadlineUtc { get; private set; }
    public int MaxApplicationsPerStudent { get; private set; }
    public InternshipPeriodStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private InternshipPeriod() { }

    public static InternshipPeriod Create(
        string name,
        PeriodDateRange dateRange,
        int maxApplicationsPerStudent,
        DateTimeOffset createdAtUtc,
        Guid? id = null,
        DateTimeOffset? finalReportDeadlineUtc = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên kỳ thực tập không được để trống.", "invalid_period_name");

        if (maxApplicationsPerStudent < 1)
            throw new BusinessRuleException("Số hồ sơ tối đa mỗi sinh viên phải lớn hơn hoặc bằng 1.", "invalid_max_applications");

        if (finalReportDeadlineUtc.HasValue && finalReportDeadlineUtc.Value < dateRange.StartDateUtc)
            throw new BusinessRuleException("Hạn nộp báo cáo cuối kỳ không được nhỏ hơn ngày bắt đầu kỳ.", "invalid_final_report_deadline");

        return new InternshipPeriod
        {
            Id = id ?? Guid.NewGuid(),
            Name = name.Trim(),
            StartDateUtc = dateRange.StartDateUtc,
            EndDateUtc = dateRange.EndDateUtc,
            ApplicationDeadlineUtc = dateRange.ApplicationDeadlineUtc,
            FinalReportDeadlineUtc = finalReportDeadlineUtc,
            MaxApplicationsPerStudent = maxApplicationsPerStudent,
            Status = InternshipPeriodStatus.Draft,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Update(string name, PeriodDateRange dateRange, int maxApplicationsPerStudent, DateTimeOffset? finalReportDeadlineUtc = null)
    {
        if (Status != InternshipPeriodStatus.Draft)
            throw new InvalidStateTransitionException(
                "Chỉ có thể chỉnh sửa thông tin kỳ thực tập khi đang ở trạng thái Draft.",
                "period_not_draft");

        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên kỳ thực tập không được để trống.", "invalid_period_name");

        if (maxApplicationsPerStudent < 1)
            throw new BusinessRuleException("Số hồ sơ tối đa mỗi sinh viên phải lớn hơn hoặc bằng 1.", "invalid_max_applications");

        if (finalReportDeadlineUtc.HasValue && finalReportDeadlineUtc.Value < dateRange.StartDateUtc)
            throw new BusinessRuleException("Hạn nộp báo cáo cuối kỳ không được nhỏ hơn ngày bắt đầu kỳ.", "invalid_final_report_deadline");

        Name = name.Trim();
        StartDateUtc = dateRange.StartDateUtc;
        EndDateUtc = dateRange.EndDateUtc;
        ApplicationDeadlineUtc = dateRange.ApplicationDeadlineUtc;
        FinalReportDeadlineUtc = finalReportDeadlineUtc;
        MaxApplicationsPerStudent = maxApplicationsPerStudent;
    }

    public void Open()
    {
        if (Status != InternshipPeriodStatus.Draft)
            throw new InvalidStateTransitionException(
                $"Không thể mở kỳ thực tập từ trạng thái {Status}.",
                "invalid_period_transition");

        Status = InternshipPeriodStatus.Open;
    }

    public void ExtendDeadline(DateTimeOffset newDeadlineUtc)
    {
        if (Status != InternshipPeriodStatus.Open)
            throw new InvalidStateTransitionException(
                "Chỉ có thể gia hạn thời hạn nộp hồ sơ khi kỳ thực tập đang ở trạng thái Open.",
                "period_not_open");

        if (newDeadlineUtc > EndDateUtc)
            throw new BusinessRuleException(
                "Hạn chót nộp hồ sơ mới không được vượt quá ngày kết thúc kỳ thực tập.",
                "invalid_application_deadline");

        if (newDeadlineUtc <= ApplicationDeadlineUtc)
            throw new BusinessRuleException(
                "Hạn chót nộp hồ sơ mới phải lớn hơn hạn chót hiện tại.",
                "invalid_deadline_extension");

        ApplicationDeadlineUtc = newDeadlineUtc;
    }

    public void Close()
    {
        if (Status != InternshipPeriodStatus.Open)
            throw new InvalidStateTransitionException(
                $"Không thể đóng kỳ thực tập từ trạng thái {Status}.",
                "invalid_period_transition");

        Status = InternshipPeriodStatus.Closed;
    }

    public void Archive(bool hasPendingApplications, bool hasActivePlacements)
    {
        if (Status != InternshipPeriodStatus.Closed)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể lưu trữ kỳ thực tập từ trạng thái Closed (hiện tại: {Status}).",
                "invalid_period_transition");

        if (hasPendingApplications || hasActivePlacements)
            throw new ConflictException(
                "Không thể lưu trữ kỳ thực tập khi vẫn còn hồ sơ đang chờ xét duyệt hoặc đợt thực tập chưa kết thúc.",
                "period_has_unfinished_work");

        Status = InternshipPeriodStatus.Archived;
    }

    public bool IsAcceptingApplications(DateTimeOffset nowUtc) =>
        Status == InternshipPeriodStatus.Open && nowUtc <= ApplicationDeadlineUtc;
}
