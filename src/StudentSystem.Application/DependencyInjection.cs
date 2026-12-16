using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using StudentSystem.Application.Common;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Application.Services.Attendance;
using StudentSystem.Application.Services.Audit;
using StudentSystem.Application.Services.Auth;
using StudentSystem.Application.Services.Companies;
using StudentSystem.Application.Services.Evaluations;
using StudentSystem.Application.Services.FinalReports;
using StudentSystem.Application.Services.InternshipPeriods;
using StudentSystem.Application.Services.Opportunities;
using StudentSystem.Application.Services.Placements;
using StudentSystem.Application.Services.Programs;
using StudentSystem.Application.Services.Progress;
using StudentSystem.Application.Services.Reports;
using StudentSystem.Application.Services.Users;
using StudentSystem.Application.Services.Xml;

namespace StudentSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuditHelper>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITrainingProgramService, TrainingProgramService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IInternshipPeriodService, InternshipPeriodService>();
        services.AddScoped<IOpportunityService, OpportunityService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IPlacementService, PlacementService>();
        services.AddScoped<IProgressEntryService, ProgressEntryService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IFinalReportService, FinalReportService>();
        services.AddScoped<IEvaluationService, EvaluationService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IInternshipXmlService, InternshipXmlService>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
