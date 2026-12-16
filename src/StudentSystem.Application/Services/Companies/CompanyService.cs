using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Companies;

namespace StudentSystem.Application.Services.Companies;

public sealed record CreateCompanyCommand(string Code, string Name, string Address, string ContactEmail, int Capacity);
public sealed record UpdateCompanyCommand(string Name, string Address, string ContactEmail, int Capacity);

public sealed record CompanyDto(
    Guid Id,
    string Code,
    string Name,
    string Address,
    string ContactEmail,
    int Capacity,
    int CurrentAcceptedCount,
    int RemainingCapacity,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public interface ICompanyService
{
    Task<IReadOnlyList<CompanyDto>> GetAllAsync(string? keyword = null, CancellationToken cancellationToken = default);
    Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CompanyDto> CreateAsync(CreateCompanyCommand command, CancellationToken cancellationToken = default);
    Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyCommand command, CancellationToken cancellationToken = default);
}

public sealed class CompanyService : ICompanyService
{
    private readonly ICompanyRepository _companies;
    private readonly IOpportunityRepository _opportunities;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public CompanyService(
        ICompanyRepository companies,
        IOpportunityRepository opportunities,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _companies = companies;
        _opportunities = opportunities;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CompanyDto>> GetAllAsync(string? keyword = null, CancellationToken cancellationToken = default)
    {
        var list = await _companies.GetAllAsync(keyword, cancellationToken);
        var result = new List<CompanyDto>(list.Count);
        foreach (var c in list)
        {
            var accepted = await _opportunities.SumAcceptedCountByCompanyAsync(c.Id, cancellationToken);
            result.Add(Map(c, accepted));
        }
        return result;
    }

    public async Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var company = await _companies.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy doanh nghiệp.", "company_not_found");
        var accepted = await _opportunities.SumAcceptedCountByCompanyAsync(company.Id, cancellationToken);
        return Map(company, accepted);
    }

    public async Task<CompanyDto> CreateAsync(CreateCompanyCommand command, CancellationToken cancellationToken = default)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        if (await _companies.ExistsByCodeAsync(code, cancellationToken))
            throw new ConflictException($"Mã doanh nghiệp '{code}' đã tồn tại.", "company_code_exists");

        var company = Company.Create(code, command.Name, command.Address, command.ContactEmail, command.Capacity, _clock.UtcNow);
        await _companies.AddAsync(company, cancellationToken);
        await _audit.RecordAsync(_currentUser.UserId, nameof(Company), company.Id, "CreateCompany", $"Code={code}; Capacity={company.Capacity}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(company, 0);
    }

    public async Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyCommand command, CancellationToken cancellationToken = default)
    {
        var company = await _companies.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy doanh nghiệp.", "company_not_found");

        var accepted = await _opportunities.SumAcceptedCountByCompanyAsync(company.Id, cancellationToken);
        company.Update(command.Name, command.Address, command.ContactEmail, command.Capacity, accepted);

        await _audit.RecordAsync(_currentUser.UserId, nameof(Company), company.Id, "UpdateCompany", $"Capacity={company.Capacity}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(company, accepted);
    }

    private static CompanyDto Map(Company c, int accepted) =>
        new(c.Id, c.Code, c.Name, c.Address, c.ContactEmail, c.Capacity, accepted, Math.Max(0, c.Capacity - accepted), c.IsActive, c.CreatedAtUtc);
}
