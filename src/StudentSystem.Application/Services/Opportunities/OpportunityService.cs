using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Opportunities;

public sealed record SearchOpportunitiesCommand(
    string? Keyword,
    Guid? PeriodId,
    string? Location,
    string? Field,
    InternshipOpportunityStatus? Status,
    bool OnlyAvailable = false,
    int Page = 1,
    int PageSize = 20);

public sealed record CreateOpportunityCommand(
    Guid PeriodId,
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    Guid? CompanyId = null);

public sealed record UpdateOpportunityCommand(
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    Guid? CompanyId = null);

public sealed record OpportunityDto(
    Guid Id,
    Guid PeriodId,
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    int AcceptedCount,
    int RemainingSlots,
    InternshipOpportunityStatus Status,
    DateTimeOffset CreatedAtUtc,
    Guid? CompanyId = null);

public interface IOpportunityService
{
    Task<PagedResult<OpportunityDto>> SearchAsync(SearchOpportunitiesCommand command, CancellationToken cancellationToken = default);
    Task<OpportunityDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OpportunityDto> CreateAsync(CreateOpportunityCommand command, CancellationToken cancellationToken = default);
    Task<OpportunityDto> UpdateAsync(Guid id, UpdateOpportunityCommand command, CancellationToken cancellationToken = default);
    Task<OpportunityDto> PublishAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OpportunityDto> CloseAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class OpportunityService : IOpportunityService
{
    private readonly IOpportunityRepository _opportunities;
    private readonly IInternshipPeriodRepository _periods;
    private readonly ICompanyRepository _companies;
    private readonly IApplicationRepository _applications;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public OpportunityService(
        IOpportunityRepository opportunities,
        IInternshipPeriodRepository periods,
        ICompanyRepository companies,
        IApplicationRepository applications,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _opportunities = opportunities;
        _periods = periods;
        _companies = companies;
        _applications = applications;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<OpportunityDto>> SearchAsync(SearchOpportunitiesCommand command, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize, 1, 100);
        var isStudent = _currentUser.Role == UserRole.Student;

        var (items, total) = await _opportunities.SearchAsync(
            command.Keyword,
            command.PeriodId,
            command.Location,
            command.Field,
            command.Status,
            command.OnlyAvailable,
            restrictToPublishedOrStudentId: isStudent,
            studentId: isStudent ? _currentUser.UserId : null,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<OpportunityDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<OpportunityDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var opp = await _opportunities.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        if (_currentUser.Role == UserRole.Student && opp.Status == InternshipOpportunityStatus.Draft)
        {
            var hasApplied = await _applications.HasActiveApplicationForOpportunityAsync(_currentUser.UserId, opp.Id, cancellationToken);
            if (!hasApplied)
                throw new ForbiddenException("Sinh viên không có quyền xem vị trí thực tập ở trạng thái nháp (Draft).", "opportunity_not_published");
        }

        return Map(opp);
    }

    public async Task<OpportunityDto> CreateAsync(CreateOpportunityCommand command, CancellationToken cancellationToken = default)
    {
        var period = await _periods.GetByIdAsync(command.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        var orgName = command.Organization;
        if (command.CompanyId.HasValue)
        {
            var company = await _companies.GetByIdAsync(command.CompanyId.Value, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy doanh nghiệp.", "company_not_found");
            if (string.IsNullOrWhiteSpace(orgName))
                orgName = company.Name;
        }

        var opp = InternshipOpportunity.Create(
            period.Id,
            period.Status,
            command.Title,
            orgName,
            command.Location,
            command.Field,
            command.Description,
            command.Requirements,
            command.Quota,
            _clock.UtcNow,
            companyId: command.CompanyId);

        await _opportunities.AddAsync(opp, cancellationToken);
        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipOpportunity), opp.Id, "CreateOpportunity", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(opp);
    }

    public async Task<OpportunityDto> UpdateAsync(Guid id, UpdateOpportunityCommand command, CancellationToken cancellationToken = default)
    {
        var opp = await _opportunities.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        var period = await _periods.GetByIdAsync(opp.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        if (command.CompanyId.HasValue)
        {
            _ = await _companies.GetByIdAsync(command.CompanyId.Value, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy doanh nghiệp.", "company_not_found");
        }

        opp.Update(
            command.Title,
            command.Organization,
            command.Location,
            command.Field,
            command.Description,
            command.Requirements,
            command.Quota,
            period.Status,
            command.CompanyId);

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipOpportunity), opp.Id, "UpdateOpportunity", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(opp);
    }

    public async Task<OpportunityDto> PublishAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var opp = await _opportunities.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        var period = await _periods.GetByIdAsync(opp.PeriodId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy kỳ thực tập.", "period_not_found");

        opp.Publish(period, _clock.UtcNow);

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipOpportunity), opp.Id, "PublishOpportunity", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(opp);
    }

    public async Task<OpportunityDto> CloseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var opp = await _opportunities.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy vị trí thực tập.", "opportunity_not_found");

        opp.Close();

        await _audit.RecordAsync(_currentUser.UserId, nameof(InternshipOpportunity), opp.Id, "CloseOpportunity", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(opp);
    }

    private static OpportunityDto Map(InternshipOpportunity o) =>
        new(
            o.Id,
            o.PeriodId,
            o.Title,
            o.Organization,
            o.Location,
            o.Field,
            o.Description,
            o.Requirements,
            o.Quota,
            o.AcceptedCount,
            o.RemainingSlots,
            o.Status,
            o.CreatedAtUtc,
            o.CompanyId);
}
