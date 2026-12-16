using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Users;

public sealed class User : AggregateRoot
{
    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    // S20: Student profile fields
    public string? StudentCode { get; private set; }
    public Guid? TrainingProgramId { get; private set; }

    // S18: CompanySupervisor link to Company
    public Guid? CompanyId { get; private set; }

    private User() { }

    public static User Create(
        string email,
        string fullName,
        string passwordHash,
        UserRole role,
        DateTimeOffset createdAtUtc,
        Guid? id = null,
        string? studentCode = null,
        Guid? trainingProgramId = null,
        Guid? companyId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new BusinessRuleException("Email không được để trống.", "invalid_email");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new BusinessRuleException("Họ tên không được để trống.", "invalid_full_name");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new BusinessRuleException("Password hash không được để trống.", "invalid_password");

        return new User
        {
            Id = id ?? Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true,
            CreatedAtUtc = createdAtUtc,
            StudentCode = string.IsNullOrWhiteSpace(studentCode) ? null : studentCode.Trim().ToUpperInvariant(),
            TrainingProgramId = trainingProgramId,
            CompanyId = companyId
        };
    }

    public void SetActiveStatus(bool isActive) => IsActive = isActive;

    public void UpdateRole(UserRole role) => Role = role;

    public void UpdateStudentProfile(string? studentCode, Guid? trainingProgramId)
    {
        if (Role != UserRole.Student)
            throw new BusinessRuleException("Chỉ tài khoản Sinh viên mới có hồ sơ chương trình đào tạo.", "not_a_student");

        StudentCode = string.IsNullOrWhiteSpace(studentCode) ? null : studentCode.Trim().ToUpperInvariant();
        TrainingProgramId = trainingProgramId;
    }

    public void LinkCompany(Guid? companyId)
    {
        CompanyId = companyId;
    }
}
