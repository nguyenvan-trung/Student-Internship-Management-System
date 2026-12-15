using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>Seed accounts of the demo backend (same as the API's DbInitializer).</summary>
public static class DemoAccounts
{
    public sealed record Account(UserRole Role, string Email, string Password, string Label, string Glyph, string ColorA, string ColorB);

    public static readonly IReadOnlyList<Account> All =
    [
        new(UserRole.Student, "student1@university.edu.vn", "Student@123", "Sinh viên", "", "#22D3EE", "#6366F1"),
        new(UserRole.InternshipCoordinator, "coordinator@university.edu.vn", "Coord@123", "Cán bộ", "", "#8B5CF6", "#F472B6"),
        new(UserRole.SystemAdministrator, "admin@university.edu.vn", "Admin@123", "Quản trị", "", "#FBBF24", "#FB7185"),
    ];
}
