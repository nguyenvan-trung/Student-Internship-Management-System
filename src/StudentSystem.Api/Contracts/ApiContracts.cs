using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Evaluations;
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
public sealed record CreateUserRequest(string Email, string FullName, string Password, UserRole Role);
public sealed record UpdateUserStatusRequest(bool IsActive, string? Reason);
public sealed record UserResponse(Guid Id, string Email, string FullName, UserRole Role, bool IsActive, DateTimeOffset CreatedAtUtc);

// ===== Internship Periods =====
public sealed record CreatePeriodRequest(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent = 3);

public sealed record UpdatePeriodRequest(
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent = 3);

public sealed record ExtendDeadlineRequest(DateTimeOffset NewDeadlineUtc, string Reason);

public sealed record PeriodResponse(
    Guid Id,
    string Name,
    DateTimeOffset StartDateUtc,
    DateTimeOffset EndDateUtc,
    DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent,
    InternshipPeriodStatus Status,
    DateTimeOffset CreatedAtUtc);

// ===== Opportunities =====
public sealed record CreateOpportunityRequest(
    Guid PeriodId,
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota);

public sealed record UpdateOpportunityRequest(
    string Title,
    string Organization,
    string Location,
    string Field,
    string Description,
    string Requirements,
    int Quota);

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
    DateTimeOffset CreatedAtUtc);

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
public sealed record AssignSupervisorRequest(string SupervisorName, string SupervisorContact, Guid? SupervisorId = null);

public sealed record PlacementResponse(
    Guid Id,
    Guid ApplicationId,
    Guid PeriodId,
    Guid StudentId,
    Guid OpportunityId,
    Guid? SupervisorId,
    string? SupervisorName,
    string? SupervisorContact,
    PlacementStatus Status,
    string? CancelReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ConfirmedAtUtc,
    DateTimeOffset? CompletedAtUtc);

// ===== Progress Entries =====
public sealed record CreateProgressEntryRequest(DateOnly EntryDate, string WorkSummary, decimal HoursSpent);
public sealed record UpdateProgressEntryRequest(DateOnly EntryDate, string WorkSummary, decimal HoursSpent);
public sealed record AddProgressFeedbackRequest(string Feedback);

public sealed record ProgressEntryResponse(
    Guid Id,
    Guid PlacementId,
    DateOnly EntryDate,
    string WorkSummary,
    decimal HoursSpent,
    string? Feedback,
    Guid? FeedbackById,
    DateTimeOffset? FeedbackAtUtc,
    DateTimeOffset CreatedAtUtc);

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
