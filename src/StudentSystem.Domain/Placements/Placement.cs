using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Placements;

public sealed class Placement : AggregateRoot
{
    public Guid ApplicationId { get; private set; }
    public Guid PeriodId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid OpportunityId { get; private set; }
    public Guid? SupervisorId { get; private set; }
    public string? SupervisorName { get; private set; }
    public string? SupervisorContact { get; private set; }
    public PlacementStatus Status { get; private set; }
    public string? CancelReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ConfirmedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    private Placement() { }

    public static Placement CreatePendingConfirmation(
        Guid applicationId,
        Guid periodId,
        Guid studentId,
        Guid opportunityId,
        DateTimeOffset createdAtUtc)
    {
        return new Placement
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            PeriodId = periodId,
            StudentId = studentId,
            OpportunityId = opportunityId,
            Status = PlacementStatus.PendingConfirmation,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Confirm(DateTimeOffset nowUtc)
    {
        if (Status != PlacementStatus.PendingConfirmation)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể xác nhận đợt thực tập từ trạng thái PendingConfirmation (hiện tại: {Status}).",
                "invalid_placement_transition");

        Status = PlacementStatus.InProgress;
        ConfirmedAtUtc = nowUtc;
    }

    /// <summary>
    /// Cancels the placement. Returns true if the opportunity slot should be released
    /// (only when cancelling from PendingConfirmation per BR-05).
    /// </summary>
    public bool Cancel(string reason)
    {
        if (Status is PlacementStatus.Completed or PlacementStatus.Cancelled)
            throw new InvalidStateTransitionException(
                $"Không thể hủy đợt thực tập đã ở trạng thái {Status}.",
                "invalid_placement_transition");

        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException(
                "Hủy đợt thực tập bắt buộc phải có lý do (Reason).",
                "cancel_reason_required");

        var shouldReleaseSlot = Status == PlacementStatus.PendingConfirmation;
        Status = PlacementStatus.Cancelled;
        CancelReason = reason.Trim();
        return shouldReleaseSlot;
    }

    public void AssignSupervisor(string supervisorName, string supervisorContact, Guid? supervisorId = null)
    {
        if (Status is PlacementStatus.Completed or PlacementStatus.Cancelled)
            throw new InvalidStateTransitionException(
                $"Không thể phân công người hướng dẫn khi đợt thực tập ở trạng thái {Status}.",
                "invalid_placement_transition");

        if (string.IsNullOrWhiteSpace(supervisorName))
            throw new BusinessRuleException("Tên người hướng dẫn không được để trống.", "invalid_supervisor_name");

        SupervisorName = supervisorName.Trim();
        SupervisorContact = supervisorContact?.Trim() ?? string.Empty;
        SupervisorId = supervisorId;
    }

    public void StartEvaluation()
    {
        if (Status != PlacementStatus.InProgress)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể chuyển sang chờ đánh giá từ trạng thái InProgress (hiện tại: {Status}).",
                "invalid_placement_transition");

        Status = PlacementStatus.AwaitingEvaluation;
    }

    public void Complete(bool hasEvaluation, DateTimeOffset nowUtc)
    {
        if (Status != PlacementStatus.AwaitingEvaluation)
            throw new InvalidStateTransitionException(
                $"Chỉ có thể chốt hoàn tất từ trạng thái AwaitingEvaluation (hiện tại: {Status}).",
                "invalid_placement_transition");

        if (!hasEvaluation)
            throw new ConflictException(
                "Không thể chốt hoàn tất đợt thực tập khi chưa có Phiếu đánh giá.",
                "evaluation_required_to_complete");

        Status = PlacementStatus.Completed;
        CompletedAtUtc = nowUtc;
    }
}
