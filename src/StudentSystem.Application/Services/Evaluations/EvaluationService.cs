using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Evaluations;

public sealed record UpsertEvaluationCommand(
    decimal AttitudeScore,
    decimal TechnicalScore,
    decimal ReportingScore,
    string Comments);

public sealed record EvaluationDto(
    Guid Id,
    Guid PlacementId,
    Guid EvaluatorId,
    UserRole EvaluatorRole,
    decimal AttitudeScore,
    decimal TechnicalScore,
    decimal ReportingScore,
    decimal TotalScore,
    EvaluationOutcome Outcome,
    string Comments,
    DateTimeOffset EvaluatedAtUtc);

public interface IEvaluationService
{
    Task<EvaluationDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default);
    Task<EvaluationDto> UpsertAsync(Guid placementId, UpsertEvaluationCommand command, CancellationToken cancellationToken = default);
}

public sealed class EvaluationService : IEvaluationService
{
    private readonly IPlacementRepository _placements;
    private readonly IInternshipPeriodRepository _periods;
    private readonly IFinalReportRepository _finalReports;
    private readonly IEvaluationRepository _evaluations;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public EvaluationService(
        IPlacementRepository placements,
        IInternshipPeriodRepository periods,
        IFinalReportRepository finalReports,
        IEvaluationRepository evaluations,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _periods = periods;
        _finalReports = finalReports;
        _evaluations = evaluations;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<EvaluationDto> GetByPlacementAsync(Guid placementId, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (_currentUser.Role == UserRole.Student)
        {
            if (placement.StudentId != _currentUser.UserId)
                throw new ForbiddenException("Bạn không có quyền xem phiếu đánh giá của sinh viên khác.", "idor_forbidden");

            // FR-07: Student can only view evaluation after Placement is Completed
            if (placement.Status != PlacementStatus.Completed)
                throw new ForbiddenException(
                    "Sinh viên chỉ được xem phiếu đánh giá sau khi đợt thực tập đã chốt hoàn tất (Completed).",
                    "evaluation_not_finalized");
        }
        else if (_currentUser.Role == UserRole.CompanySupervisor && placement.SupervisorId != _currentUser.UserId)
        {
            throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }
        else if (_currentUser.Role == UserRole.LecturerSupervisor && placement.LecturerSupervisorId != _currentUser.UserId)
        {
            throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }

        var evaluation = await _evaluations.GetByPlacementIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Đợt thực tập này chưa có phiếu đánh giá.", "evaluation_not_found");

        return Map(evaluation);
    }

    public async Task<EvaluationDto> UpsertAsync(Guid placementId, UpsertEvaluationCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        // S17, S18, S19: Supervisors can only evaluate placements assigned to them
        if (_currentUser.Role == UserRole.CompanySupervisor && placement.SupervisorId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không được phân công chấm điểm đợt thực tập này.", "supervisor_not_assigned");
        if (_currentUser.Role == UserRole.LecturerSupervisor && placement.LecturerSupervisorId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không được phân công chấm điểm đợt thực tập này.", "supervisor_not_assigned");

        // FR-07 & BR-08: Only allow creating/updating evaluation while Placement is AwaitingEvaluation
        if (placement.Status != PlacementStatus.AwaitingEvaluation)
            throw new ConflictException(
                $"Chỉ được lập hoặc cập nhật phiếu đánh giá khi đợt thực tập đang ở trạng thái AwaitingEvaluation (hiện tại: {placement.Status}).",
                "placement_not_awaiting_evaluation");

        // S27: Block grading if period requires final report (FinalReportDeadlineUtc set) or report exists and is not Approved
        var period = await _periods.GetByIdAsync(placement.PeriodId, cancellationToken);
        var finalReport = await _finalReports.GetByPlacementIdAsync(placementId, cancellationToken);
        if ((period?.FinalReportDeadlineUtc is not null || finalReport is not null) &&
            finalReport?.Status != FinalReportStatus.Approved)
        {
            throw new ConflictException(
                "Không thể chấm điểm khi báo cáo cuối kỳ chưa được nộp và phê duyệt (Approved).",
                "final_report_not_approved");
        }

        var scores = new EvaluationScores(command.AttitudeScore, command.TechnicalScore, command.ReportingScore);
        var now = _clock.UtcNow;

        var existing = await _evaluations.GetByPlacementIdAsync(placementId, cancellationToken);
        Evaluation evaluation;
        string action;

        if (existing is null)
        {
            evaluation = Evaluation.Create(placementId, _currentUser.UserId, scores, command.Comments, now, _currentUser.Role);
            await _evaluations.AddAsync(evaluation, cancellationToken);
            action = "CreateEvaluation";
        }
        else
        {
            existing.Update(_currentUser.UserId, scores, command.Comments, now, _currentUser.Role);
            evaluation = existing;
            action = "UpdateEvaluation";
        }

        await _audit.RecordAsync(
            _currentUser.UserId,
            nameof(Evaluation),
            evaluation.Id,
            action,
            $"Role={_currentUser.Role}; TotalScore={evaluation.TotalScore}; Outcome={evaluation.Outcome}",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(evaluation);
    }

    private static EvaluationDto Map(Evaluation e) =>
        new(
            e.Id,
            e.PlacementId,
            e.EvaluatorId,
            e.EvaluatorRole,
            e.AttitudeScore,
            e.TechnicalScore,
            e.ReportingScore,
            e.TotalScore,
            e.Outcome,
            e.Comments,
            e.EvaluatedAtUtc);
}
