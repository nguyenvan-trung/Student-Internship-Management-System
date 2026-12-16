using Microsoft.AspNetCore.Authorization;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.Authorization;

public static class AuthorizationPolicies
{
    public const string RequireStudent = "RequireStudent";
    public const string RequireCoordinator = "RequireCoordinator";
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireCompanySupervisor = "RequireCompanySupervisor";
    public const string RequireLecturerSupervisor = "RequireLecturerSupervisor";
    public const string RequireCoordinatorOrAdmin = "RequireCoordinatorOrAdmin";
    public const string RequireStudentOrCoordinator = "RequireStudentOrCoordinator";
    public const string RequireCoordinatorOrSupervisor = "RequireCoordinatorOrSupervisor";
    public const string RequirePlacementParticipant = "RequirePlacementParticipant";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(RequireStudent, policy =>
            policy.RequireRole(nameof(UserRole.Student)));

        options.AddPolicy(RequireCoordinator, policy =>
            policy.RequireRole(nameof(UserRole.InternshipCoordinator)));

        options.AddPolicy(RequireAdmin, policy =>
            policy.RequireRole(nameof(UserRole.SystemAdministrator)));

        options.AddPolicy(RequireCompanySupervisor, policy =>
            policy.RequireRole(nameof(UserRole.CompanySupervisor)));

        options.AddPolicy(RequireLecturerSupervisor, policy =>
            policy.RequireRole(nameof(UserRole.LecturerSupervisor)));

        options.AddPolicy(RequireCoordinatorOrAdmin, policy =>
            policy.RequireRole(nameof(UserRole.InternshipCoordinator), nameof(UserRole.SystemAdministrator)));

        options.AddPolicy(RequireStudentOrCoordinator, policy =>
            policy.RequireRole(nameof(UserRole.Student), nameof(UserRole.InternshipCoordinator)));

        options.AddPolicy(RequireCoordinatorOrSupervisor, policy =>
            policy.RequireRole(
                nameof(UserRole.InternshipCoordinator),
                nameof(UserRole.CompanySupervisor),
                nameof(UserRole.LecturerSupervisor)));

        options.AddPolicy(RequirePlacementParticipant, policy =>
            policy.RequireRole(
                nameof(UserRole.Student),
                nameof(UserRole.InternshipCoordinator),
                nameof(UserRole.CompanySupervisor),
                nameof(UserRole.LecturerSupervisor)));
    }
}
