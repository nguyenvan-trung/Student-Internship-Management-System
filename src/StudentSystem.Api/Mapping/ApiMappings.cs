using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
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
using StudentSystem.Application.Services.Users;

namespace StudentSystem.Api.Mapping;

public static class ApiMappings
{
    public static PagedResponse<TDest> ToPagedResponse<TSrc, TDest>(
        this PagedResult<TSrc> paged, Func<TSrc, TDest> map) =>
        new(paged.Items.Select(map).ToList(), paged.Page, paged.PageSize, paged.TotalCount, paged.TotalPages);

    public static AuthTokenResponse ToResponse(this AuthResult r) =>
        new(r.AccessToken, r.RefreshToken, r.ExpiresAtUtc,
            new AuthUserResponse(r.User.Id, r.User.Email, r.User.FullName, r.User.Role, r.User.IsActive));

    public static UserResponse ToResponse(this UserDto d) =>
        new(d.Id, d.Email, d.FullName, d.Role, d.IsActive, d.CreatedAtUtc, d.StudentCode, d.TrainingProgramId, d.CompanyId);

    public static TrainingProgramResponse ToResponse(this TrainingProgramDto d) =>
        new(d.Id, d.Code, d.Name, d.Faculty, d.CreatedAtUtc);

    public static StudentProfileResponse ToResponse(this StudentProfileDto d) =>
        new(d.Id, d.Email, d.FullName, d.StudentCode, d.TrainingProgramId, d.TrainingProgramCode, d.TrainingProgramName, d.IsActive);

    public static CompanyResponse ToResponse(this CompanyDto d) =>
        new(d.Id, d.Code, d.Name, d.Address, d.ContactEmail, d.Capacity, d.CurrentAcceptedCount, d.RemainingCapacity, d.IsActive, d.CreatedAtUtc);

    public static PeriodResponse ToResponse(this PeriodDto d) =>
        new(d.Id, d.Name, d.StartDateUtc, d.EndDateUtc, d.ApplicationDeadlineUtc,
            d.MaxApplicationsPerStudent, d.Status, d.CreatedAtUtc, d.FinalReportDeadlineUtc);

    public static OpportunityResponse ToResponse(this OpportunityDto d) =>
        new(d.Id, d.PeriodId, d.Title, d.Organization, d.Location, d.Field, d.Description,
            d.Requirements, d.Quota, d.AcceptedCount, d.RemainingSlots, d.Status, d.CreatedAtUtc, d.CompanyId);

    public static ApplicationResponse ToResponse(this ApplicationDto d) =>
        new(d.Id, d.PeriodId, d.StudentId, d.OpportunityId, d.Status, d.CoverLetter,
            d.ReviewReason, d.CreatedAtUtc, d.SubmittedAtUtc, d.ReviewedAtUtc, d.ReviewedById, d.CreatedPlacementId);

    public static PlacementResponse ToResponse(this PlacementDto d) =>
        new(d.Id, d.ApplicationId, d.PeriodId, d.StudentId, d.OpportunityId, d.SupervisorId,
            d.SupervisorName, d.SupervisorContact, d.LecturerSupervisorId, d.LecturerSupervisorName,
            d.LecturerSupervisorContact, d.StartDateUtc, d.EndDateUtc, d.Status, d.CancelReason,
            d.CreatedAtUtc, d.ConfirmedAtUtc, d.CompletedAtUtc);

    public static ProgressEntryResponse ToResponse(this ProgressEntryDto d) =>
        new(d.Id, d.PlacementId, d.EntryDate, d.WeekNumber, d.DueDateUtc, d.SubmittedAtUtc, d.IsLate,
            d.WorkSummary, d.HoursSpent, d.Feedback, d.FeedbackById, d.FeedbackAtUtc, d.CreatedAtUtc);

    public static AttendanceRecordResponse ToResponse(this AttendanceRecordDto d) =>
        new(d.Id, d.PlacementId, d.StudentId, d.Date, d.Status, d.Note, d.RecordedById, d.RecordedAtUtc);

    public static AttendanceSummaryResponse ToResponse(this AttendanceSummaryDto d) =>
        new(d.PlacementId, d.TotalDays, d.PresentCount, d.AbsentCount, d.ExcusedCount,
            d.Records.Select(r => r.ToResponse()).ToList());

    public static FinalReportResponse ToResponse(this FinalReportDto d) =>
        new(d.Id, d.PlacementId, d.StudentId, d.Title, d.Content, d.AttachmentUrl, d.DueDateUtc,
            d.SubmittedAtUtc, d.IsLate, d.Status, d.ReviewerId, d.ReviewFeedback, d.ReviewedAtUtc);

    public static EvaluationResponse ToResponse(this EvaluationDto d) =>
        new(d.Id, d.PlacementId, d.EvaluatorId, d.EvaluatorRole, d.AttitudeScore, d.TechnicalScore, d.ReportingScore,
            d.TotalScore, d.Outcome, d.Comments, d.EvaluatedAtUtc);

    public static AuditLogResponse ToResponse(this AuditLogDto d) =>
        new(d.Id, d.ActorId, d.EntityType, d.EntityId, d.Action, d.Reason, d.CreatedAtUtc);
}
