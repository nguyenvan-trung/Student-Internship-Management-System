using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Placements;

public sealed record CancelPlacementCommand(string Reason);

public sealed record AssignSupervisorCommand(
    string SupervisorName,
    string SupervisorContact,
    Guid? SupervisorId = null,
    Guid? LecturerSupervisorId = null,
    string? LecturerSupervisorName = null,
    string? LecturerSupervisorContact = null);

public sealed record PlacementDto(
    Guid Id,
    Guid ApplicationId,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    Guid? SupervisorId,
    string? SupervisorName,
    string? SupervisorContact,
    Guid? LecturerSupervisorId,
    string? LecturerSupervisorName,
    string? LecturerSupervisorContact,
    DateTimeOffset? StartDateUtc,
    DateTimeOffset? EndDateUtc,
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
    private readonly IInternshipPeriodRepository _periods;
    private readonly IUserRepository _users;
    private readonly IFinalReportRepository _finalReports;
    private readonly IEvaluationRepository _evaluations;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public PlacementService(
        IPlacementRepository placements,
        IApplicationRepository applications,
        IOpportunityRepository opportunities,
        IInternshipPeriodRepository periods,
        IUserRepository users,
        IFinalReportRepository finalReports,
        IEvaluationRepository evaluations,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _placements = placements;
        _applications = applications;
        _opportunities = opportunities;
        _periods = periods;
        _users = users;
        _finalReports = finalReports;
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

        // S17, S18, S19: Scope list by role & assignment
        Guid? studentFilter = _currentUser.Role == UserRole.Student ? _currentUser.UserId : null;
        Guid? companySupFilter = _currentUser.Role == UserRole.CompanySupervisor ? _currentUser.UserId : null;
        Guid? lecturerSupFilter = _currentUser.Role == UserRole.LecturerSupervisor ? _currentUser.UserId : null;

        var (items, total) = await _placements.GetPagedAsync(
            studentFilter, companySupFilter, lecturerSupFilter, periodId, status, page, pageSize, cancellationToken);

        return new PagedResult<PlacementDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<PlacementDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var placement = await _placements.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đợt thực tập.", "placement_not_found");

        EnsureCanViewPlacement(placement);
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

        // S23: Prevent overlapping placement date ranges across ALL periods (adjacent allowed)
        if (placement.StartDateUtc.HasValue && placement.EndDateUtc.HasValue)
        {
            var activeAcrossPeriods = await _placements.GetActivePlacementsByStudentAcrossAllPeriodsAsync(
                placement.StudentId, placement.Id, cancellationToken);
            foreach (var existing in activeAcrossPeriods)
            {
                if (existing.StartDateUtc.HasValue && existing.EndDateUtc.HasValue &&
                    Placement.RangesOverlap(placement.StartDateUtc.Value, placement.EndDateUtc.Value, existing.StartDateUtc.Value, existing.EndDateUtc.Value))
                {
                    throw new ConflictException(
                        "Thời gian đợt thực tập này bị chồng lấn với một đợt thực tập đang hoạt động khác của bạn.",
                        "placement_date_overlap");
                }
            }
        }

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

        var compName = command.SupervisorName;
        var compContact = command.SupervisorContact;
        if (command.SupervisorId.HasValue)
        {
            var compUser = await _users.GetByIdAsync(command.SupervisorId.Value, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy tài khoản Người hướng dẫn doanh nghiệp.", "supervisor_not_found");
            if (compUser.Role != UserRole.CompanySupervisor)
                throw new BusinessRuleException("Tài khoản được chọn không phải vai trò CompanySupervisor.", "invalid_supervisor_role");
            if (string.IsNullOrWhiteSpace(compName)) compName = compUser.FullName;
            if (string.IsNullOrWhiteSpace(compContact)) compContact = compUser.Email;
        }

        var lectName = command.LecturerSupervisorName;
        var lectContact = command.LecturerSupervisorContact;
        if (command.LecturerSupervisorId.HasValue)
        {
            var lectUser = await _users.GetByIdAsync(command.LecturerSupervisorId.Value, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy tài khoản Giảng viên hướng dẫn.", "lecturer_not_found");
            if (lectUser.Role != UserRole.LecturerSupervisor)
                throw new BusinessRuleException("Tài khoản được chọn không phải vai trò LecturerSupervisor.", "invalid_lecturer_role");
            if (string.IsNullOrWhiteSpace(lectName)) lectName = lectUser.FullName;
            if (string.IsNullOrWhiteSpace(lectContact)) lectContact = lectUser.Email;
        }

        placement.AssignSupervisor(compName, compContact, command.SupervisorId, command.LecturerSupervisorId, lectName, lectContact);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "AssignSupervisor",
            $"CompanySup={compName}; LecturerSup={lectName}", cancellationToken);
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

        // S27: If the period requires a final report (FinalReportDeadlineUtc set) OR a report was submitted,
        // block completion until the final report is Approved.
        var period = await _periods.GetByIdAsync(placement.PeriodId, cancellationToken);
        var finalReport = await _finalReports.GetByPlacementIdAsync(placement.Id, cancellationToken);
        if ((period?.FinalReportDeadlineUtc is not null || finalReport is not null) &&
            finalReport?.Status != FinalReportStatus.Approved)
        {
            throw new ConflictException(
                "Không thể chốt hoàn tất đợt thực tập khi báo cáo cuối kỳ chưa được nộp và phê duyệt (Approved).",
                "final_report_not_approved");
        }

        var hasEvaluation = await _evaluations.ExistsByPlacementIdAsync(placement.Id, cancellationToken);
        placement.Complete(hasEvaluation, _clock.UtcNow);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "CompletePlacement", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(placement);
    }

    private void EnsureCanViewPlacement(Placement placement)
    {
        switch (_currentUser.Role)
        {
            case UserRole.Student when placement.StudentId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không có quyền xem đợt thực tập của sinh viên khác.", "idor_forbidden");
            case UserRole.CompanySupervisor when placement.SupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
            case UserRole.LecturerSupervisor when placement.LecturerSupervisorId != _currentUser.UserId:
                throw new ForbiddenException("Bạn không được phân công hướng dẫn đợt thực tập này.", "supervisor_not_assigned");
        }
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
            p.LecturerSupervisorId,
            p.LecturerSupervisorName,
            p.LecturerSupervisorContact,
            p.StartDateUtc,
            p.EndDateUtc,
            p.Status,
            p.CancelReason,
            p.CreatedAtUtc,
            p.ConfirmedAtUtc,
            p.CompletedAtUtc);
}
