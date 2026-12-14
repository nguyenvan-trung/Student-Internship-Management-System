using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.InternshipPeriods;

public sealed record PeriodDateRange
{
    public DateTimeOffset StartDateUtc { get; }
    public DateTimeOffset EndDateUtc { get; }
    public DateTimeOffset ApplicationDeadlineUtc { get; }

    public PeriodDateRange(
        DateTimeOffset startDateUtc,
        DateTimeOffset endDateUtc,
        DateTimeOffset applicationDeadlineUtc)
    {
        if (startDateUtc >= endDateUtc)
            throw new BusinessRuleException(
                "Ngày bắt đầu kỳ thực tập phải nhỏ hơn ngày kết thúc.",
                "invalid_period_dates");

        if (applicationDeadlineUtc > endDateUtc)
            throw new BusinessRuleException(
                "Hạn chót nộp hồ sơ không được lớn hơn ngày kết thúc kỳ thực tập.",
                "invalid_application_deadline");

        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        ApplicationDeadlineUtc = applicationDeadlineUtc;
    }
}
