using Microsoft.AspNetCore.Authorization;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.Authorization;

public static class AuthorizationPolicies
{
    public const string RequireStudent = "RequireStudent";
    public const string RequireCoordinator = "RequireCoordinator";
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireCoordinatorOrAdmin = "RequireCoordinatorOrAdmin";
    public const string RequireStudentOrCoordinator = "RequireStudentOrCoordinator";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(RequireStudent, policy =>
            policy.RequireRole(nameof(UserRole.Student)));

        options.AddPolicy(RequireCoordinator, policy =>
            policy.RequireRole(nameof(UserRole.InternshipCoordinator)));

        options.AddPolicy(RequireAdmin, policy =>
            policy.RequireRole(nameof(UserRole.SystemAdministrator)));

        options.AddPolicy(RequireCoordinatorOrAdmin, policy =>
            policy.RequireRole(nameof(UserRole.InternshipCoordinator), nameof(UserRole.SystemAdministrator)));

        options.AddPolicy(RequireStudentOrCoordinator, policy =>
            policy.RequireRole(nameof(UserRole.Student), nameof(UserRole.InternshipCoordinator)));
    }
}
