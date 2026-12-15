using System.Text.Json.Serialization;

namespace InternHub.Desktop.Models;

// Mirrors StudentSystem.Api/Contracts/ApiContracts.cs. Enums travel as strings (JsonStringEnumConverter).

public enum UserRole { Student, InternshipCoordinator, SystemAdministrator, CompanySupervisor }
public enum PeriodStatus { Draft, Open, Closed, Archived }
public enum OpportunityStatus { Draft, Published, Closed }
public enum ApplicationStatus { Draft, Submitted, UnderReview, Accepted, Rejected, Withdrawn }
public enum PlacementStatus { PendingConfirmation, InProgress, AwaitingEvaluation, Completed, Cancelled }
public enum EvaluationOutcome { Pass, Fail }
public enum ReviewDecision { Accept, Reject }

public record AuthUser(Guid Id, string Email, string FullName, UserRole Role, bool IsActive);

public record AuthTokenResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc, AuthUser User);

public record UserResponse(Guid Id, string Email, string FullName, UserRole Role, bool IsActive, DateTimeOffset CreatedAtUtc);

public record CreateUserRequest(string Email, string FullName, string Password, UserRole Role);

public record PeriodResponse(
    Guid Id, string Name, DateTimeOffset StartDateUtc, DateTimeOffset EndDateUtc, DateTimeOffset ApplicationDeadlineUtc,
    int MaxApplicationsPerStudent, PeriodStatus Status, DateTimeOffset CreatedAtUtc);

public record PeriodInput(string Name, DateTimeOffset StartDateUtc, DateTimeOffset EndDateUtc, DateTimeOffset ApplicationDeadlineUtc, int MaxApplicationsPerStudent);

public record OpportunityResponse(
    Guid Id, Guid PeriodId, string Title, string Organization, string Location, string Field, string Description,
    string Requirements, int Quota, int AcceptedCount, int RemainingSlots, OpportunityStatus Status, DateTimeOffset CreatedAtUtc);

public record OpportunityInput(string Title, string Organization, string Location, string Field, string Description, string Requirements, int Quota);

public record OpportunityCreateInput(
    Guid PeriodId, string Title, string Organization, string Location, string Field, string Description, string Requirements, int Quota);

public record OpportunitySearch(
    string? Keyword = null, Guid? PeriodId = null, string? Location = null, string? Field = null,
    OpportunityStatus? Status = null, bool? OnlyAvailable = null, int Page = 1, int PageSize = 20);

public record ApplicationResponse(
    Guid Id, Guid PeriodId, Guid StudentId, Guid OpportunityId, ApplicationStatus Status, string CoverLetter, string? ReviewReason,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? SubmittedAtUtc, DateTimeOffset? ReviewedAtUtc, Guid? ReviewedById, Guid? CreatedPlacementId);

public record PlacementResponse(
    Guid Id, Guid ApplicationId, Guid PeriodId, Guid StudentId, Guid OpportunityId, Guid? SupervisorId, string? SupervisorName,
    string? SupervisorContact, PlacementStatus Status, string? CancelReason, DateTimeOffset CreatedAtUtc, DateTimeOffset? ConfirmedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public record ProgressEntryResponse(
    Guid Id, Guid PlacementId, DateOnly EntryDate, string WorkSummary, decimal HoursSpent, string? Feedback, Guid? FeedbackById,
    DateTimeOffset? FeedbackAtUtc, DateTimeOffset CreatedAtUtc);

public record ProgressEntryInput(DateOnly EntryDate, string WorkSummary, decimal HoursSpent);

public record EvaluationInput(decimal AttitudeScore, decimal TechnicalScore, decimal ReportingScore, string Comments);

public record EvaluationResponse(
    Guid Id, Guid PlacementId, Guid EvaluatorId, decimal AttitudeScore, decimal TechnicalScore, decimal ReportingScore,
    decimal TotalScore, EvaluationOutcome Outcome, string Comments, DateTimeOffset EvaluatedAtUtc);

public record AuditLogResponse(Guid Id, Guid ActorId, string EntityType, Guid EntityId, string Action, string? Reason, DateTimeOffset CreatedAtUtc);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages)
{
    public static PagedResponse<T> From(IEnumerable<T> all, int page, int pageSize)
    {
        var list = all.ToList();
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResponse<T>(items, page, pageSize, list.Count, Math.Max(1, (int)Math.Ceiling(list.Count / (double)pageSize)));
    }
}

public record ApiErrorResponse(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("traceId")] string? TraceId,
    [property: JsonPropertyName("errors")] Dictionary<string, string[]>? Errors);

public static class Scoring
{
    /// <summary>total = round(0.3·Attitude + 0.5·Technical + 0.2·Reporting, 2); Pass when total ≥ 5.</summary>
    public static (decimal Total, EvaluationOutcome Outcome) Calculate(decimal attitude, decimal technical, decimal reporting)
    {
        var total = Math.Round(0.3m * attitude + 0.5m * technical + 0.2m * reporting, 2, MidpointRounding.AwayFromZero);
        return (total, total >= 5m ? EvaluationOutcome.Pass : EvaluationOutcome.Fail);
    }
}
