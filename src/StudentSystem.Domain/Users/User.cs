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

    private User() { }

    public static User Create(
        string email,
        string fullName,
        string passwordHash,
        UserRole role,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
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
            CreatedAtUtc = createdAtUtc
        };
    }

    public void SetActiveStatus(bool isActive)
    {
        IsActive = isActive;
    }

    public void UpdateRole(UserRole role)
    {
        Role = role;
    }
}
