using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Progress;

public sealed class ProgressEntry : Entity
{
    public Guid PlacementId { get; private set; }
    public DateOnly EntryDate { get; private set; }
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
        DateTimeOffset createdAtUtc)
    {
        Validate(workSummary, hoursSpent);

        return new ProgressEntry
        {
            Id = Guid.NewGuid(),
            PlacementId = placementId,
            EntryDate = entryDate,
            WorkSummary = workSummary.Trim(),
            HoursSpent = hoursSpent,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Update(DateOnly entryDate, string workSummary, decimal hoursSpent)
    {
        if (!string.IsNullOrWhiteSpace(Feedback))
            throw new ConflictException(
                "Không thể chỉnh sửa nhật ký tiến độ đã có phản hồi.",
                "progress_entry_locked_after_feedback");

        Validate(workSummary, hoursSpent);

        EntryDate = entryDate;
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

    private static void Validate(string workSummary, decimal hoursSpent)
    {
        if (string.IsNullOrWhiteSpace(workSummary))
            throw new BusinessRuleException("Nội dung công việc (WorkSummary) không được để trống.", "work_summary_required");

        if (hoursSpent <= 0 || hoursSpent > 24)
            throw new BusinessRuleException("Số giờ làm việc (HoursSpent) phải nằm trong khoảng (0, 24].", "invalid_hours_spent");
    }
}
