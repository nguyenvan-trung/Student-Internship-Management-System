using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Companies;

public sealed class Company : AggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public int Capacity { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// Optimistic concurrency token to guard company-wide capacity (S22).
    /// </summary>
    public uint Version { get; private set; }

    private Company() { }

    public static Company Create(
        string code,
        string name,
        string address,
        string contactEmail,
        int capacity,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleException("Mã doanh nghiệp không được để trống.", "invalid_company_code");
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên doanh nghiệp không được để trống.", "invalid_company_name");
        if (capacity <= 0)
            throw new BusinessRuleException("Sức chứa doanh nghiệp (Capacity) phải lớn hơn 0.", "invalid_company_capacity");

        return new Company
        {
            Id = id ?? Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Address = address?.Trim() ?? string.Empty,
            ContactEmail = contactEmail?.Trim() ?? string.Empty,
            Capacity = capacity,
            IsActive = true,
            CreatedAtUtc = createdAtUtc,
            Version = 1
        };
    }

    public void Update(string name, string address, string contactEmail, int capacity, int currentAcceptedAcrossCompany)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên doanh nghiệp không được để trống.", "invalid_company_name");
        if (capacity <= 0)
            throw new BusinessRuleException("Sức chứa doanh nghiệp (Capacity) phải lớn hơn 0.", "invalid_company_capacity");
        if (capacity < currentAcceptedAcrossCompany)
            throw new ConflictException(
                $"Không thể giảm sức chứa doanh nghiệp ({capacity}) xuống thấp hơn số suất đã duyệt ({currentAcceptedAcrossCompany}).",
                "company_capacity_below_accepted");

        Name = name.Trim();
        Address = address?.Trim() ?? string.Empty;
        ContactEmail = contactEmail?.Trim() ?? string.Empty;
        Capacity = capacity;
        Version++;
    }

    public void EnsureAndTouchCapacity(int currentAcceptedAcrossCompany)
    {
        if (currentAcceptedAcrossCompany >= Capacity)
            throw new ConflictException(
                $"Doanh nghiệp '{Name}' đã đạt giới hạn sức chứa ({currentAcceptedAcrossCompany}/{Capacity}).",
                "company_capacity_exceeded");

        Version++;
    }
}
