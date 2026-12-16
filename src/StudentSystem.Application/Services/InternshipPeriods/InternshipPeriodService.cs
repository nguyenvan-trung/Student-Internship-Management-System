using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.InternshipPeriods;

namespace StudentSystem.Application.Services.InternshipPeriods;

public sealed record CreatePeriodCommand(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent,
    DateTimeOffset? FinalReportDeadlineUtc = null);

public sealed record UpdatePeriodCommand(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent,
    DateTimeOffset? FinalReportDeadlineUtc = null);

public sealed record ExtendDeadlineCommand(DateTimeOffset NewDeadlineUtc, string Reason);

public sealed record PeriodDto(
    Guid Id,
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent,
    InternshipPeriodStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? FinalReportDeadlineUtc = null);

public interface IInternshipPeriodService
{
    Task<IReadOnlyList<PeriodDto>> GetAllAsync(InternshipPeriodStatus? status, CancellationToken cancellationToken = default);
    Task<PeriodDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PeriodDto> CreateAsync(CreatePeriodCommand command, CancellationToken cancellationToken = default);
    Task<PeriodDto> UpdateAsync(Guid id, UpdatePeriodCommand command, CancellationToken cancellationToken = default);
    Task<PeriodDto> OpenAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PeriodDto> ExtendDeadlineAsync(Guid id, ExtendDeadlineCommand command, CancellationToken cancellationToken = default);
    Task<PeriodDto> CloseAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PeriodDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class InternshipPeriodService : IInternshipPeriodService
{
    private readonly IInternshipPeriodRepository _periods;
    private readonly IOpportunityRepository _opportunities;
    private readonly IApplicationRepository _applications;
    private readonly IPlacementRepository _placements;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public InternshipPeriodService(
        IInternshipPeriodRepository periods,
        IOpportunityRepository opportunities,
        IApplicationRepository applications,
        IPlacementRepository placements,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _periods = periods;
        _opportunities = opportunities;
        _applications = applications;
        _placements = placements;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PeriodDto>> GetAllAsync(InternshipPeriodStatus? status, CancellationToken cancellationToken = default)
    {
        var list = await _periods.GetAllAsync(status, cancellationToken);
        return list.Select(Map).ToList();
    }

    public async Task<PeriodDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");
        return Map(period);
    }

    public async Task<PeriodDto> CreateAsync(CreatePeriodCommand command, CancellationToken cancellationToken = default)
    {
        var range = new PeriodDateRange(command.StartDateUtc, command.EndDateUtc, command.ApplicationDeadlineUtc);
        var period = InternshipPeriod.Create(command.Name, range, command.MaxApplicationsPerStudent, _clock.UtcNow,
            finalReportDeadlineUtc: command.FinalReportDeadlineUtc);

        await _periods.AddAsync(period, cancellationToken);
        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "CreatePeriod", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    public async Task<PeriodDto> UpdateAsync(Guid id, UpdatePeriodCommand command, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        var range = new PeriodDateRange(command.StartDateUtc, command.EndDateUtc, command.ApplicationDeadlineUtc);
        period.Update(command.Name, range, command.MaxApplicationsPerStudent, command.FinalReportDeadlineUtc);

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "UpdatePeriod", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    public async Task<PeriodDto> OpenAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        period.Open();

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "OpenPeriod", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    public async Task<PeriodDto> ExtendDeadlineAsync(Guid id, ExtendDeadlineCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new BusinessRuleException("Gia hạn thời gian nộp hồ sơ bắt buộc phải có lý do.", "reason_required");

        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        period.ExtendDeadline(command.NewDeadlineUtc);

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "ExtendDeadline", command.Reason, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    public async Task<PeriodDto> CloseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        period.Close();

        // Auto-close all Published opportunities in this period (FR-02 / 4.1)
        var opportunities = await _opportunities.GetByPeriodIdAsync(period.Id, cancellationToken);
        foreach (var opp in opportunities)
        {
            opp.ForceCloseFromPeriod();
        }

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "ClosePeriod", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    public async Task<PeriodDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        var hasPendingApps = await _applications.HasPendingApplicationsInPeriodAsync(period.Id, cancellationToken);
        var hasUnfinishedPlacements = await _placements.HasUnfinishedPlacementsInPeriodAsync(period.Id, cancellationToken);

        period.Archive(hasPendingApps, hasUnfinishedPlacements);

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipPeriod), period.Id, "ArchivePeriod", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(period);
    }

    private static PeriodDto Map(InternshipPeriod p) =>
        new(p.Id, p.Name, p.StartDateUtc, p.EndDateUtc, p.ApplicationDeadlineUtc, p.MaxApplicationsPerStudent, p.Status, p.CreatedAtUtc, p.FinalReportDeadlineUtc);
}
