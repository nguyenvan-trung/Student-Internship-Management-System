using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Applications;

public sealed record CreateApplicationCommand(Guid OpportunityId, string CoverLetter);
public sealed record UpdateApplicationCommand(string CoverLetter);
public sealed record WithdrawApplicationCommand(string? Reason);

public enum ReviewDecision
{
    Accept = 1,
    Reject = 2
}

public sealed record ReviewApplicationCommand(ReviewDecision Decision, string? Reason);

public sealed record ApplicationDto(
    Guid Id,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    ApplicationStatus Status,
    string CoverLetter,
    string? ReviewReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? ReviewedAtUtc,
    Guid? ReviewedById,
    Guid? CreatedPlacementId = null);

public interface IApplicationService
{
    Task<PagedResult<ApplicationDto>> GetListAsync(
        Guid? periodId, Guid? opportunityId, ApplicationStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ApplicationDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationDto> CreateDraftAsync(CreateApplicationCommand command, CancellationToken cancellationToken = default);
    Task<ApplicationDto> UpdateDraftAsync(Guid id, UpdateApplicationCommand command, CancellationToken cancellationToken = default);
    Task<ApplicationDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationDto> WithdrawAsync(Guid id, WithdrawApplicationCommand command, CancellationToken cancellationToken = default);
    Task<ApplicationDto> StartReviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationDto> ReviewAsync(Guid id, ReviewApplicationCommand command, CancellationToken cancellationToken = default);
}

public sealed class ApplicationService : IApplicationService
{
    private readonly IApplicationRepository _applications;
    private readonly IOpportunityRepository _opportunities;
    private readonly IInternshipPeriodRepository _periods;
    private readonly ICompanyRepository _companies;
    private readonly IPlacementRepository _placements;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public ApplicationService(
        IApplicationRepository applications,
        IOpportunityRepository opportunities,
        IInternshipPeriodRepository periods,
        ICompanyRepository companies,
        IPlacementRepository placements,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _applications = applications;
        _opportunities = opportunities;
        _periods = periods;
        _companies = companies;
        _placements = placements;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ApplicationDto>> GetListAsync(
        Guid? periodId, Guid? opportunityId, ApplicationStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // BR-07: Student can only view their own applications
        Guid? studentFilter = _currentUser.Role == UserRole.Student ? _currentUser.UserId : null;

        var (items, total) = await _applications.GetPagedAsync(studentFilter, periodId, opportunityId, status, page, pageSize, cancellationToken);
        return new PagedResult<ApplicationDto>(items.Select(a => Map(a)).ToList(), page, pageSize, total);
    }

    public async Task<ApplicationDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        if (_currentUser.Role == UserRole.Student && app.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền xem hồ sơ ứng tuyển của sinh viên khác.", "idor_forbidden");

        return Map(app);
    }

    public async Task<ApplicationDto> CreateDraftAsync(CreateApplicationCommand command, CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.GetByIdAsync(command.OpportunityId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        var period = await _periods.GetByIdAsync(opportunity.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        var studentId = _currentUser.UserId;
        await ValidateEligibilityForApplyAsync(studentId, period, opportunity, isCreatingNew: true, cancellationToken);

        var application = Domain.Applications.Application.CreateDraft(
            period.Id,
            studentId,
            opportunity.Id,
            command.CoverLetter,
            _clock.UtcNow);

        await _applications.AddAsync(application, cancellationToken);
        await _audit.RecordAsync(studentId, nameof(Domain.Applications.Application), application.Id, "CreateApplicationDraft", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(application);
    }

    public async Task<ApplicationDto> UpdateDraftAsync(Guid id, UpdateApplicationCommand command, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        if (app.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền chỉnh sửa hồ sơ của sinh viên khác.", "idor_forbidden");

        app.UpdateDraft(command.CoverLetter);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(app);
    }

    public async Task<ApplicationDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        if (app.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền nộp hồ sơ của sinh viên khác.", "idor_forbidden");

        var opportunity = await _opportunities.GetByIdAsync(app.OpportunityId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        var period = await _periods.GetByIdAsync(app.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        await ValidateEligibilityForApplyAsync(app.StudentId, period, opportunity, isCreatingNew: false, cancellationToken);

        app.Submit(_clock.UtcNow);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), app.Id, "SubmitApplication", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(app);
    }

    public async Task<ApplicationDto> WithdrawAsync(Guid id, WithdrawApplicationCommand command, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        if (app.StudentId != _currentUser.UserId)
            throw new ForbiddenException("Bạn không có quyền rút hồ sơ của sinh viên khác.", "idor_forbidden");

        app.Withdraw(command.Reason);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), app.Id, "WithdrawApplication", command.Reason, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(app);
    }

    public async Task<ApplicationDto> StartReviewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        app.StartReview();

        await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), app.Id, "StartReviewApplication", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(app);
    }

    public async Task<ApplicationDto> ReviewAsync(Guid id, ReviewApplicationCommand command, CancellationToken cancellationToken = default)
    {
        var app = await _applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy hồ sơ ứng tuyển.", "application_not_found");

        var now = _clock.UtcNow;
        Guid? createdPlacementId = null;

        if (command.Decision == ReviewDecision.Reject)
        {
            app.Reject(_currentUser.UserId, now, command.Reason ?? string.Empty);
            await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), app.Id, "RejectApplication", command.Reason, cancellationToken);
        }
        else
        {
            // BR-04: Student cannot already have an active Placement in the same period
            if (await _placements.HasActivePlacementInPeriodAsync(app.StudentId, app.PeriodId, cancellationToken))
                throw new ConflictException(
                    "Sinh viên đã có đợt thực tập đang hoạt động trong kỳ này.",
                    "student_already_has_active_placement");

            var opportunity = await _opportunities.GetByIdAsync(app.OpportunityId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

            var period = await _periods.GetByIdAsync(app.PeriodId, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

            // S22: Enforce company-wide capacity across ALL opportunities of that company (with optimistic concurrency)
            if (opportunity.CompanyId.HasValue)
            {
                var company = await _companies.GetByIdAsync(opportunity.CompanyId.Value, cancellationToken);
                if (company is not null)
                {
                    var acceptedAcrossCompany = await _opportunities.SumAcceptedCountByCompanyAsync(company.Id, cancellationToken);
                    company.EnsureAndTouchCapacity(acceptedAcrossCompany);
                }
            }

            // S23: Prevent overlapping placement date ranges across ALL periods for this student (adjacent allowed)
            var activeAcrossPeriods = await _placements.GetActivePlacementsByStudentAcrossAllPeriodsAsync(app.StudentId, null, cancellationToken);
            foreach (var existing in activeAcrossPeriods)
            {
                if (existing.StartDateUtc.HasValue && existing.EndDateUtc.HasValue &&
                    Placement.RangesOverlap(period.StartDateUtc, period.EndDateUtc, existing.StartDateUtc.Value, existing.EndDateUtc.Value))
                {
                    throw new ConflictException(
                        "Thời gian thực tập bị trùng lấn với một đợt thực tập khác của sinh viên ở kỳ khác.",
                        "placement_date_overlap");
                }
            }

            // BR-05: Reserve slot (increments AcceptedCount, auto-closes if Quota reached, throws 409 if full)
            opportunity.ReserveSlot();
            app.Accept(_currentUser.UserId, now, command.Reason);

            var placement = Placement.CreatePendingConfirmation(
                app.Id,
                app.PeriodId,
                app.StudentId,
                app.OpportunityId,
                now,
                period.StartDateUtc,
                period.EndDateUtc);

            createdPlacementId = placement.Id;
            await _placements.AddAsync(placement, cancellationToken);
            await _audit.RecordAsync(_currentUser.UserId, nameof(Domain.Applications.Application), app.Id, "AcceptApplication", command.Reason, cancellationToken);
            await _audit.RecordAsync(_currentUser.UserId, nameof(Placement), placement.Id, "CreatePlacementPendingConfirmation", null, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(app, createdPlacementId);
    }

    private async Task ValidateEligibilityForApplyAsync(
        Guid studentId,
        InternshipPeriod period,
        InternshipOpportunity opportunity,
        bool isCreatingNew,
        CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        // BR-01 & BR-02
        if (period.Status != InternshipPeriodStatus.Open)
            throw new ConflictException("Kỳ thực tập hiện không mở nhận hồ sơ.", "period_not_open");

        if (now > period.ApplicationDeadlineUtc)
            throw new ConflictException("Đã quá hạn chót nộp hồ sơ của kỳ thực tập.", "application_deadline_passed");

        if (opportunity.Status != InternshipOpportunityStatus.Published)
            throw new ConflictException("Vị trí thực tập hiện không còn nhận hồ sơ.", "opportunity_not_published");

        // BR-04
        if (await _placements.HasActivePlacementInPeriodAsync(studentId, period.Id, cancellationToken))
            throw new ConflictException("Sinh viên đã có đợt thực tập đang hoạt động trong kỳ này.", "student_already_has_active_placement");

        // BR-03
        if (isCreatingNew)
        {
            if (await _applications.HasActiveApplicationForOpportunityAsync(studentId, opportunity.Id, cancellationToken))
                throw new ConflictException("Bạn đã có hồ sơ đang hiệu lực cho vị trí thực tập này.", "duplicate_application");

            var activeCount = await _applications.CountActiveApplicationsInPeriodAsync(studentId, period.Id, cancellationToken);
            if (activeCount >= period.MaxApplicationsPerStudent)
                throw new ConflictException(
                    $"Bạn đã đạt giới hạn tối đa {period.MaxApplicationsPerStudent} hồ sơ hiệu lực trong kỳ thực tập này.",
                    "max_applications_exceeded");
        }
    }

    private static ApplicationDto Map(Domain.Applications.Application a, Guid? createdPlacementId = null) =>
        new(
            a.Id,
            a.PeriodId,
            a.StudentId,
            a.OpportunityId,
            a.Status,
            a.CoverLetter,
            a.ReviewReason,
            a.CreatedAtUtc,
            a.SubmittedAtUtc,
            a.ReviewedAtUtc,
            a.ReviewedById,
            createdPlacementId);
}
