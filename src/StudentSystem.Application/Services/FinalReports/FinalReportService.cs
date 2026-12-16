using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.FinalReports;

public sealed record SubmitFinalReportCommand(string Title, string Content, string? AttachmentUrl);
public sealed record ReviewFinalReportCommand(FinalReportStatus Decision, string? Feedback);

public sealed record FinalReportDto(
    Guid Id,
    Guid PlacementId,
    Guid StudentId,
    string Title,
    string Content,
    string? AttachmentUrl,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset SubmittedAtUtc,
    bool IsLate,
    FinalReportStatus Status,
    Guid? ReviewerId,
    string? ReviewFeedback,
    DateTimeOffset? ReviewedAtUtc);

public interface IFinalReportService
{
    Task<FinalReportDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<FinalReportDto> SubmitAsync(Guid placementId, SubmitFinalReportCommand command, CancellationToken cancellationToken = default);
    Task<FinalReportDto> ReviewAsync(Guid placementId, ReviewFinalReportCommand command, CancellationToken cancellationToken = default);
}

public sealed class FinalReportService : IFinalReportService
{
    private readonly IPlacementRepository _placements;
    private readonly IInternshipPeriodRepository _periods;
    private readonly IFinalReportRepository _reports;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public FinalReportService(
        IPlacementRepository placements,
        IInternshipPeriodRepository periods,
        IFinalReportRepository reports,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _periods = periods;
        _reports = reports;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<FinalReportDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanAccessPlacement(placement);

        var report = await _reports.GetByPlacementIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Đợt thực tập này chưa có báo cáo cuối kỳ.", "final_report_not_found");

        return Map(report);
    }

    public async Task<FinalReportDto> SubmitAsync(Guid placementId, SubmitFinalReportCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (placement.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền nộp báo cáo cho đợt thực tập của sinh viên khác.", "idor_forbidden");

        if (placement.Status is not (PlacementStatus.InProgress or PlacementStatus.AwaitingEvaluation))
            throw new ConflictException(
                $"Chỉ được nộp báo cáo cuối kỳ khi đợt thực tập ở trạng thái InProgress hoặc AwaitingEvaluation (hiện tại: {placement.Status}).",
                "invalid_placement_for_final_report");

        var period = await _periods.GetByIdAsync(placement.PeriodId, cancellationToken);
        var now = _clock.UtcNow;

        // S27: Enforce final report deadline
        if (period?.FinalReportDeadlineUtc is not null && now > period.FinalReportDeadlineUtc.Value)
            throw new ConflictException(
                "Đã quá hạn nộp báo cáo cuối kỳ của kỳ thực tập.",
                "final_report_deadline_passed");

        var existing = await _reports.GetByPlacementIdAsync(placementId, cancellationToken);
        FinalReport report;
        string action;

        if (existing is null)
        {
            report = FinalReport.SubmitNew(
                placementId,
                placement.StudentId,
                command.Title,
                command.Content,
                command.AttachmentUrl,
                period?.FinalReportDeadlineUtc,
                now);
            await _reports.AddAsync(report, cancellationToken);
            action = "SubmitFinalReport";
        }
        else
        {
            existing.Resubmit(command.Title, command.Content, command.AttachmentUrl, now);
            report = existing;
            action = "ResubmitFinalReport";
        }

        await _audit.RecordAsync(_currentUser.UserId, nameof(FinalReport), report.Id, action, report.Title, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(report);
    }

    public async Task<FinalReportDto> ReviewAsync(Guid placementId, ReviewFinalReportCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanReview(placement);

        if (placement.Status is PlacementStatus.Completed or PlacementStatus.Cancelled)
            throw new ConflictException($"Không thể xét báo cáo khi đợt thực tập đã ở trạng thái {placement.Status}.", "placement_closed");

        var report = await _reports.GetByPlacementIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Đợt thực tập này chưa có báo cáo cuối kỳ.", "final_report_not_found");

        report.Review(command.Decision, command.Feedback, _currentUser.UserId, _clock.UtcNow);

        await _audit.RecordAsync(_currentUser.UserId, nameof(FinalReport), report.Id, $"ReviewFinalReport:{command.Decision}", command.Feedback, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(report);
    }

    private void EnsureCanAccessPlacement(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.Student when placement.StudentId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không có quyền xem báo cáo của sinh viên khác.", "idor_forbidden");
            case UserRole.CompanySupervisor when placement.SupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }
    }

    private void EnsureCanReview(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.InternshipCoordinator:
                return;
            case UserRole.CompanySupervisor when placement.SupervisorId == _currentUser.UserId:
                return;
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId == _currentUser.UserId:
                return;
            default:
                throw new ForbiddenException("Bạn không có quyền xem xét báo cáo cuối kỳ cho đợt thực tập này.", "final_report_review_forbidden");
        }
    }

    private static FinalReportDto Map(FinalReport r) =>
        new(r.Id, r.PlacementId, r.StudentId, r.Title, r.Content, r.AttachmentUrl,
            r.DueDateUtc, r.SubmittedAtUtc, r.IsLate, r.Status, r.ReviewerId, r.ReviewFeedback, r.ReviewedAtUtc);
}
