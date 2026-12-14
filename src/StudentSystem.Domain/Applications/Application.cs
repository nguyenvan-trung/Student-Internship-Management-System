using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Applications;

public sealed class Application : AggregateRoot
{
    public Guid PeriodId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid OpportunityId { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public string CoverLetter { get; private set; } = string.Empty;
    public string? ReviewReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public Guid? ReviewedById { get; private set; }

    /// <summary>
    /// Optimistic concurrency token preventing concurrent state changes/reviews on the same application.
    /// </summary>
    public uint Version { get; private set; }

    private Application() { }

    public static Application CreateDraft(
        Guid periodId,
        Guid studentId,
        Guid opportunityId,
        string coverLetter,
        DateTimeOffset createdAtUtc)
    {
        return new Application
        {
            Id = Guid.NewGuid(),
            PeriodId = periodId,
            StudentId = studentId,
            OpportunityId = opportunityId,
            Status = ApplicationStatus.Draft,
            CoverLetter = coverLetter?.Trim() ?? string.Empty,
            CreatedAtUtc = createdAtUtc,
            Version = 1
        };
    }

    public void UpdateDraft(string coverLetter)
    {
        if (Status != ApplicationStatus.Draft)
            throw new InvalidStateTransitionException(
                "Chỉ có thể chỉnh sửa hồ sơ ứng tuyển khi đang ở trạng thái Draft.",
                "application_not_draft");

        CoverLetter = coverLetter?.Trim() ?? string.Empty;
        Version++;
    }

    public void Submit(DateTimeOffset nowUtc)
    {
        if (Status != ApplicationStatus.Draft)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể nộp hồ sơ từ trạng thái Draft (hiện tại: {Status}).",
                "invalid_application_transition");

        if (string.IsNullOrWhiteSpace(CoverLetter))
            throw new BusinessRuleException(
                "Thư giới thiệu (CoverLetter) không được để trống khi nộp hồ sơ.",
                "cover_letter_required");

        Status = ApplicationStatus.Submitted;
        SubmittedAtUtc = nowUtc;
        Version++;
    }

    public void Withdraw(string? reason = null)
    {
        if (Status is not (ApplicationStatus.Draft or ApplicationStatus.Submitted or ApplicationStatus.UnderReview))
            throw new InvalidStateTransitionException(
                $"Không thể rút hồ sơ ở trạng thái {Status}.",
                "invalid_application_transition");

        Status = ApplicationStatus.Withdrawn;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            ReviewReason = reason.Trim();
        }
        Version++;
    }

    public void StartReview()
    {
        if (Status != ApplicationStatus.Submitted)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể chuyển hồ sơ sang UnderReview từ trạng thái Submitted (hiện tại: {Status}).",
                "invalid_application_transition");

        Status = ApplicationStatus.UnderReview;
        Version++;
    }

    public void Accept(Guid reviewerId, DateTimeOffset nowUtc, string? note = null)
    {
        if (Status is not (ApplicationStatus.Submitted or ApplicationStatus.UnderReview))
            throw new InvalidStateTransitionException(
                $"Không thể chấp nhận hồ sơ từ trạng thái {Status}.",
                "invalid_application_transition");

        Status = ApplicationStatus.Accepted;
        ReviewedById = reviewerId;
        ReviewedAtUtc = nowUtc;
        ReviewReason = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        Version++;
    }

    public void Reject(Guid reviewerId, DateTimeOffset nowUtc, string reason)
    {
        if (Status is not (ApplicationStatus.Submitted or ApplicationStatus.UnderReview))
            throw new InvalidStateTransitionException(
                $"Không thể từ chối hồ sơ từ trạng thái {Status}.",
                "invalid_application_transition");

        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException(
                "Từ chối hồ sơ bắt buộc phải có lý do (Reason).",
                "reject_reason_required");

        Status = ApplicationStatus.Rejected;
        ReviewedById = reviewerId;
        ReviewedAtUtc = nowUtc;
        ReviewReason = reason.Trim();
        Version++;
    }
}
