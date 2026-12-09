using Microsoft.AspNetCore.Identity;

namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class StudentSystemUser : IdentityUser<Guid>
{
    public required string FullName { get; set; }
    public Guid DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
}
