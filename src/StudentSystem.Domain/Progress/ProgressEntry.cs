using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Progress;

public sealed class ProgressEntry : Entity
{
    public Guid PlacementId { get; private set; }
    public DateOnly EntryDate { get; private set; }
    public int? WeekNumber { get; private set; }
    public DateTimeOffset? DueDateUtc { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public bool IsLate { get; private set; }
    public string WorkSummary { get; private set; } = string.Empty;
    public decimal HoursSpent { get; private set; }
    public string? Feedback { get; private set; }
    public Guid? FeedbackById { get; private set; }
    public DateTimeOffset? FeedbackAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private ProgressEntry() { }

    public static ProgressEntry Create(
        Guid placementId,
        DateOnly entryDate,
        string workSummary,
        decimal hoursSpent,
        DateTimeOffset createdAtUtc,
        int? weekNumber = null,
        DateTimeOffset? dueDateUtc = null)
    {
        Validate(workSummary, hoursSpent, weekNumber);

        return new ProgressEntry
        {
            Id = Guid.NewGuid(),
            PlacementId = placementId,
            EntryDate = entryDate,
            WeekNumber = weekNumber,
            DueDateUtc = dueDateUtc,
            SubmittedAtUtc = createdAtUtc,
            IsLate = dueDateUtc.HasValue && createdAtUtc > dueDateUtc.Value,
            WorkSummary = workSummary.Trim(),
            HoursSpent = hoursSpent,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Update(
        DateOnly entryDate,
        string workSummary,
        decimal hoursSpent,
        int? weekNumber = null,
        DateTimeOffset? dueDateUtc = null,
        DateTimeOffset? nowUtc = null)
    {
        if (!string.IsNullOrWhiteSpace(Feedback))
            throw new ConflictException(
                "Không thể chỉnh sửa nhật ký tiến độ đã có phản hồi.",
                "progress_entry_locked_after_feedback");

        Validate(workSummary, hoursSpent, weekNumber);

        EntryDate = entryDate;
        if (weekNumber.HasValue) WeekNumber = weekNumber;
        if (dueDateUtc.HasValue) DueDateUtc = dueDateUtc;
        if (nowUtc.HasValue)
        {
            SubmittedAtUtc = nowUtc.Value;
            IsLate = DueDateUtc.HasValue && SubmittedAtUtc > DueDateUtc.Value;
        }
        WorkSummary = workSummary.Trim();
        HoursSpent = hoursSpent;
    }

    public void AddFeedback(string feedback, Guid feedbackById, DateTimeOffset feedbackAtUtc)
    {
        if (string.IsNullOrWhiteSpace(feedback))
            throw new BusinessRuleException("Nội dung phản hồi không được để trống.", "feedback_required");

        Feedback = feedback.Trim();
        FeedbackById = feedbackById;
        FeedbackAtUtc = feedbackAtUtc;
    }

    private static void Validate(string workSummary, decimal hoursSpent, int? weekNumber)
    {
        if (string.IsNullOrWhiteSpace(workSummary))
            throw new BusinessRuleException("Nội dung công việc (WorkSummary) không được để trống.", "work_summary_required");

        if (hoursSpent <= 0 || hoursSpent > 24)
            throw new BusinessRuleException("Số giờ làm việc (HoursSpent) phải nằm trong khoảng (0, 24].", "invalid_hours_spent");

        if (weekNumber.HasValue && weekNumber.Value < 1)
            throw new BusinessRuleException("Số tuần (WeekNumber) phải lớn hơn hoặc bằng 1.", "invalid_week_number");
    }
}
