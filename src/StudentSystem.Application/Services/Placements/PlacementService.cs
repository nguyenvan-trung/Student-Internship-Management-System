using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Placements;

public sealed record CancelPlacementCommand(string Reason);
public sealed record AssignSupervisorCommand(string SupervisorName, string SupervisorContact, Guid? SupervisorId = null);

public sealed record PlacementDto(
    Guid Id,
    Guid ApplicationId,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    Guid? SupervisorId,
    string? SupervisorName,
    string? SupervisorContact,
    PlacementStatus Status,
    string? CancelReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ConfirmedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public interface IPlacementService
{
    Task<PagedResult<PlacementDto>> GetListAsync(
        Guid? periodId, PlacementStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PlacementDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PlacementDto> ConfirmAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PlacementDto> CancelAsync(Guid id, CancelPlacementCommand command, CancellationToken cancellationToken = default);
    Task<PlacementDto> AssignSupervisorAsync(Guid id, AssignSupervisorCommand command, CancellationToken cancellationToken = default);
    Task<PlacementDto> StartEvaluationAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PlacementDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class PlacementService : IPlacementService
{
    private readonly IPlacementRepository _placements;
    private readonly IApplicationRepository _applications;
    private readonly IOpportunityRepository _opportunities;
    private readonly IEvaluationRepository _evaluations;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public PlacementService(
        IPlacementRepository placements,
        IApplicationRepository applications,
        IOpportunityRepository opportunities,
        IEvaluationRepository evaluations,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _applications = applications;
        _opportunities = opportunities;
        _evaluations = evaluations;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PlacementDto>> GetListAsync(
        Guid? periodId, PlacementStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        Guid? studentFilter = _currentUser.Role == UserRole.Student ? _currentUser.UserId : null;
        var (items, total) = await _placements.GetPagedAsync(studentFilter, periodId, status, page, pageSize, cancellationToken);

        return new PagedResult<PlacementDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<PlacementDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (_currentUser.Role == UserRole.Student && placement.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền xem đợt thực tập của sinh viên khác.", "idor_forbidden");

        return Map(placement);
    }

    public async Task<PlacementDto> ConfirmAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (placement.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Chỉ sinh viên sở hữu mới có thể xác nhận đợt thực tập này.", "idor_forbidden");

        if (await _placements.HasActivePlacementInPeriodAsync(placement.StudentId, placement.PeriodId, cancellationToken))
            throw new ConflictException("Sinh viên đã có đợt thực tập đang hoạt động trong kỳ này.", "student_already_has_active_placement");

        var now = _clock.UtcNow;
        placement.Confirm(now);

        // BR-04: Auto-withdraw all other pending Applications of this student in the same period
        var pendingApps = await _applications.GetPendingByStudentInPeriodAsync(
            placement.StudentId, placement.PeriodId, placement.ApplicationId, cancellationToken);

        foreach (var otherApp in pendingApps)
        {
            otherApp.Withdraw("Tự động rút do sinh viên đã xác nhận một đợt thực tập khác trong cùng kỳ.");
            await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), otherApp.Id, "AutoWithdrawApplication", $"ConfirmedPlacementId={placement.Id}", cancellationToken);
        }

        // BR-04 & BR-05: Auto-cancel all other PendingConfirmation Placements and release their opportunity slots
        var otherOffers = await _placements.GetOtherPendingConfirmationsInPeriodAsync(
            placement.StudentId, placement.PeriodId, placement.Id, cancellationToken);

        foreach (var offer in otherOffers)
        {
            var releaseSlot = offer.Cancel("Tự động hủy do sinh viên đã xác nhận một đợt thực tập khác trong cùng kỳ.");
            if (releaseSlot)
            {
                var opp = await _opportunities.GetByIdAsync(offer.OpportunityId, cancellationToken);
                opp?.ReleaseSlot();
            }

            await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), offer.Id, "AutoCancelPlacement", $"ConfirmedPlacementId={placement.Id}", cancellationToken);
        }

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "ConfirmPlacement", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    public async Task<PlacementDto> CancelAsync(Guid id, CancelPlacementCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        if (_currentUser.Role == UserRole.Student)
        {
            if (placement.StudentId != _currentUser.UserId)
                throw new ForbiddenException("Bạn không có quyền hủy đợt thực tập của sinh viên khác.", "idor_forbidden");

            if (placement.Status != PlacementStatus.PendingConfirmation)
                throw new ForbiddenException(
                    "Sinh viên chỉ được từ chối đề nghị thực tập khi đang ở trạng thái PendingConfirmation.",
                    "student_cannot_cancel_active_placement");
        }

        var shouldReleaseSlot = placement.Cancel(command.Reason);
        if (shouldReleaseSlot)
        {
            var opp = await _opportunities.GetByIdAsync(placement.OpportunityId, cancellationToken);
            opp?.ReleaseSlot();
        }

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "CancelPlacement", command.Reason, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    public async Task<PlacementDto> AssignSupervisorAsync(Guid id, AssignSupervisorCommand command, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        placement.AssignSupervisor(command.SupervisorName, command.SupervisorContact, command.SupervisorId);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "AssignSupervisor", command.SupervisorName, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    public async Task<PlacementDto> StartEvaluationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        placement.StartEvaluation();

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "StartEvaluation", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    public async Task<PlacementDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        var hasEvaluation = await _evaluations.ExistsByPlacementIdAsync(placement.Id, cancellationToken);
        placement.Complete(hasEvaluation, _clock.UtcNow);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "CompletePlacement", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    private static PlacementDto Map(Placement p) =>
        new(
            p.Id,
            p.ApplicationId,
            p.PeriodId,
            p.StudentId,
            p.OpportunityId,
            p.SupervisorId,
            p.SupervisorName,
            p.SupervisorContact,
            p.Status,
            p.CancelReason,
            p.CreatedAtUtc,
            p.ConfirmedAtUtc,
            p.CompletedAtUtc);
}
