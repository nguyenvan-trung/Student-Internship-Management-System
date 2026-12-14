using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Evaluations;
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
    private readonly IEvaluationRepository _evaluations;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public EvaluationService(
        IPlacementRepository placements,
        IEvaluationRepository evaluations,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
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

        var evaluation = await _evaluations.GetByPlacementIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Đợt thực tập này chưa có phiếu đánh giá.", "evaluation_not_found");

        return Map(evaluation);
    }

    public async Task<EvaluationDto> UpsertAsync(Guid placementId, UpsertEvaluationCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(placementId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        // FR-07 & BR-08: Only allow creating/updating evaluation while Placement is AwaitingEvaluation
        if (placement.Status != PlacementStatus.AwaitingEvaluation)
            throw new ConflictException(
                $"Chỉ được lập hoặc cập nhật phiếu đánh giá khi đợt thực tập đang ở trạng thái AwaitingEvaluation (hiện tại: {placement.Status}).",
                "placement_not_awaiting_evaluation");

        var scores = new EvaluationScores(command.AttitudeScore, command.TechnicalScore, command.ReportingScore);
        var now = _clock.UtcNow;

        var existing = await _evaluations.GetByPlacementIdAsync(placementId, cancellationToken);
        Evaluation evaluation;
        string action;

        if (existing is null)
        {
            evaluation = Evaluation.Create(placementId, _currentUser.UserId, scores, command.Comments, now);
            await _evaluations.AddAsync(evaluation, cancellationToken);
            action = "CreateEvaluation";
        }
        else
        {
            existing.Update(_currentUser.UserId, scores, command.Comments, now);
            evaluation = existing;
            action = "UpdateEvaluation";
        }

        await _audit.RecordAsync(
            _currentUser.UserId,
            nameof(Evaluation),
            evaluation.Id,
            action,
            $"TotalScore={evaluation.TotalScore}; Outcome={evaluation.Outcome}",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(evaluation);
    }

    private static EvaluationDto Map(Evaluation e) =>
        new(
            e.Id,
            e.PlacementId,
            e.EvaluatorId,
            e.AttitudeScore,
            e.TechnicalScore,
            e.ReportingScore,
            e.TotalScore,
            e.Outcome,
            e.Comments,
            e.EvaluatedAtUtc);
}
