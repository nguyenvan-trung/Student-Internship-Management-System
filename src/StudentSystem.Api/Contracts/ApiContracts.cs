using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.Contracts;

// ===== Auth =====
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
public sealed record AuthUserResponse(Guid Id, string Email, string FullName, UserRole Role, bool IsActive);
public sealed record AuthTokenResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc, AuthUserResponse User);

// ===== Users =====
public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    UserRole Role,
    string? StudentCode = null,
    Guid? TrainingProgramId = null,
    Guid? CompanyId = null);

public sealed record UpdateUserStatusRequest(bool IsActive, string? Reason);

public sealed record UserResponse(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    string? StudentCode = null,
    Guid? TrainingProgramId = null,
    Guid? CompanyId = null);

// ===== Training Programs & Student Profiles (S20) =====
public sealed record CreateTrainingProgramRequest(string Code, string Name, string Faculty);
public sealed record UpdateTrainingProgramRequest(string Name, string Faculty);
public sealed record UpdateStudentProfileRequest(string? StudentCode, Guid? TrainingProgramId);
public sealed record TrainingProgramResponse(Guid Id, string Code, string Name, string Faculty, DateTimeOffset CreatedAtUtc);
public sealed record StudentProfileResponse(
    Guid Id,
    string Email,
    string FullName,
    string? StudentCode,
    Guid? TrainingProgramId,
    string? TrainingProgramCode,
    string? TrainingProgramName,
    bool IsActive);

// ===== Companies (S21, S22) =====
public sealed record CreateCompanyRequest(string Code, string Name, string Address, string ContactEmail, int Capacity);
public sealed record UpdateCompanyRequest(string Name, string Address, string ContactEmail, int Capacity);
public sealed record CompanyResponse(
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

// ===== Internship Periods =====
public sealed record CreatePeriodRequest(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent = 3,
    DateTimeOffset? FinalReportDeadlineUtc = null);

public sealed record UpdatePeriodRequest(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent = 3,
    DateTimeOffset? FinalReportDeadlineUtc = null);

public sealed record ExtendDeadlineRequest(DateTimeOffset NewDeadlineUtc, string Reason);

public sealed record PeriodResponse(
    Guid Id,
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent,
    InternshipPeriodStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? FinalReportDeadlineUtc = null);

// ===== Opportunities =====
public sealed record CreateOpportunityRequest(
    Guid PeriodId,
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    Guid? CompanyId = null);

public sealed record UpdateOpportunityRequest(
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    Guid? CompanyId = null);

public sealed record OpportunityResponse(
    Guid Id,
    Guid PeriodId,
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota,
    int AcceptedCount,
    int RemainingSlots,
    InternshipOpportunityStatus Status,
    DateTimeOffset CreatedAtUtc,
    Guid? CompanyId = null);

// ===== Applications =====
public sealed record CreateApplicationRequest(Guid OpportunityId, string CoverLetter);
public sealed record UpdateApplicationRequest(string CoverLetter);
public sealed record WithdrawApplicationRequest(string? Reason);
public sealed record ReviewApplicationRequest(ReviewDecision Decision, string? Reason);

public sealed record ApplicationResponse(
    Guid Id,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    ApplicationStatus Status,
    string CoverLetter,
    string? ReviewReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? ReviewedAtUtc,
    Guid? ReviewedById,
    Guid? CreatedPlacementId);

// ===== Placements =====
public sealed record CancelPlacementRequest(string Reason);

public sealed record AssignSupervisorRequest(
    string SupervisorName,
    string SupervisorContact,
    Guid? SupervisorId = null,
    Guid? LecturerSupervisorId = null,
    string? LecturerSupervisorName = null,
    string? LecturerSupervisorContact = null);

public sealed record PlacementResponse(
    Guid Id,
    Guid ApplicationId,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    Guid? SupervisorId,
    string? SupervisorName,
    string? SupervisorContact,
    Guid? LecturerSupervisorId,
    string? LecturerSupervisorName,
    string? LecturerSupervisorContact,
    DateTimeOffset? StartDateUtc,
    DateTimeOffset? EndDateUtc,
    PlacementStatus Status,
    string? CancelReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ConfirmedAtUtc,
    DateTimeOffset? CompletedAtUtc);

// ===== Progress Entries (S24) =====
public sealed record CreateProgressEntryRequest(
    DateOnly EntryDate,
    string WorkSummary,
    decimal HoursSpent,
    int? WeekNumber = null,
    DateTimeOffset? DueDateUtc = null);

public sealed record UpdateProgressEntryRequest(
    DateOnly EntryDate,
    string WorkSummary,
    decimal HoursSpent,
    int? WeekNumber = null,
    DateTimeOffset? DueDateUtc = null);

public sealed record AddProgressFeedbackRequest(string Feedback);

public sealed record ProgressEntryResponse(
    Guid Id,
    Guid PlacementId,
    DateOnly EntryDate,
    int? WeekNumber,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset SubmittedAtUtc,
    bool IsLate,
    string WorkSummary,
    decimal HoursSpent,
    string? Feedback,
    Guid? FeedbackById,
    DateTimeOffset? FeedbackAtUtc,
    DateTimeOffset CreatedAtUtc);

// ===== Attendance (S25) =====
public sealed record UpsertAttendanceRequest(DateOnly Date, AttendanceStatus Status, string? Note = null);
public sealed record AttendanceRecordResponse(
    Guid Id,
    Guid PlacementId,
    Guid StudentId,
    DateOnly Date,
    AttendanceStatus Status,
    string? Note,
    Guid RecordedById,
    DateTimeOffset RecordedAtUtc);

public sealed record AttendanceSummaryResponse(
    Guid PlacementId,
    int TotalDays,
    int PresentCount,
    int AbsentCount,
    int ExcusedCount,
    IReadOnlyList<AttendanceRecordResponse> Records);

// ===== Final Reports (S26, S27) =====
public sealed record SubmitFinalReportRequest(string Title, string Content, string? AttachmentUrl = null);
public sealed record ReviewFinalReportRequest(FinalReportStatus Decision, string? Feedback = null);
public sealed record FinalReportResponse(
    Guid Id,
    Guid PlacementId,
    Guid StudentId,
    string Title,
    string Content,
    string? AttachmentUrl,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset SubmittedAtUtc,
    bool IsLate,
    FinalReportStatus Status,
    Guid? ReviewerId,
    string? ReviewFeedback,
    DateTimeOffset? ReviewedAtUtc);

// ===== Evaluations =====
public sealed record UpsertEvaluationRequest(
    decimal AttitudeScore,
    decimal TechnicalScore,
    decimal ReportingScore,
    string Comments);

public sealed record EvaluationResponse(
    Guid Id,
    Guid PlacementId,
    Guid EvaluatorId,
    UserRole EvaluatorRole,
    decimal AttitudeScore,
    decimal TechnicalScore,
    decimal ReportingScore,
    decimal TotalScore,
    EvaluationOutcome Outcome,
    string Comments,
    DateTimeOffset EvaluatedAtUtc);

// ===== Audit Logs =====
public sealed record AuditLogResponse(
    Guid Id,
    Guid ActorId,
    string EntityType,
    Guid EntityId,
    string Action,
    string? Reason,
    DateTimeOffset CreatedAtUtc);
