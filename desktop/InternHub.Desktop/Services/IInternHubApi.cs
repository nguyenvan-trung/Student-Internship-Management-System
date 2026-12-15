using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>Every /api/v1 endpoint the desktop app uses. Implemented by the HTTP client and by the in-memory demo backend.</summary>
public interface IInternHubApi
{
    // Auth
    Task<AuthTokenResponse> LoginAsync(string email, string password);
    Task LogoutAsync(string refreshToken);

    // Users
    Task<AuthUser> GetMeAsync();
    Task<PagedResponse<UserResponse>> GetUsersAsync(UserRole? role = null, bool? isActive = null, int page = 1, int pageSize = 20);
    Task<UserResponse> CreateUserAsync(CreateUserRequest request);
    Task<UserResponse> SetUserStatusAsync(Guid id, bool isActive, string? reason);

    // Periods
    Task<IReadOnlyList<PeriodResponse>> GetPeriodsAsync(PeriodStatus? status = null);
    Task<PeriodResponse> GetPeriodAsync(Guid id);
    Task<PeriodResponse> CreatePeriodAsync(PeriodInput input);
    Task<PeriodResponse> UpdatePeriodAsync(Guid id, PeriodInput input);
    Task<PeriodResponse> OpenPeriodAsync(Guid id);
    Task<PeriodResponse> ClosePeriodAsync(Guid id);
    Task<PeriodResponse> ArchivePeriodAsync(Guid id);
    Task<PeriodResponse> ExtendDeadlineAsync(Guid id, DateTimeOffset newDeadlineUtc, string reason);

    // Opportunities
    Task<PagedResponse<OpportunityResponse>> SearchOpportunitiesAsync(OpportunitySearch search);
    Task<OpportunityResponse> GetOpportunityAsync(Guid id);
    Task<OpportunityResponse> CreateOpportunityAsync(OpportunityCreateInput input);
    Task<OpportunityResponse> UpdateOpportunityAsync(Guid id, OpportunityInput input);
    Task<OpportunityResponse> PublishOpportunityAsync(Guid id);
    Task<OpportunityResponse> CloseOpportunityAsync(Guid id);

    // Applications
    Task<PagedResponse<ApplicationResponse>> GetApplicationsAsync(
        Guid? periodId = null, Guid? opportunityId = null, ApplicationStatus? status = null, int page = 1, int pageSize = 20);
    Task<ApplicationResponse> GetApplicationAsync(Guid id);
    Task<ApplicationResponse> CreateApplicationAsync(Guid opportunityId, string coverLetter);
    Task<ApplicationResponse> UpdateApplicationAsync(Guid id, string coverLetter);
    Task<ApplicationResponse> SubmitApplicationAsync(Guid id);
    Task<ApplicationResponse> WithdrawApplicationAsync(Guid id, string? reason);
    Task<ApplicationResponse> StartReviewAsync(Guid id);
    Task<ApplicationResponse> ReviewApplicationAsync(Guid id, ReviewDecision decision, string? reason);

    // Placements
    Task<PagedResponse<PlacementResponse>> GetPlacementsAsync(Guid? periodId = null, PlacementStatus? status = null, int page = 1, int pageSize = 20);
    Task<PlacementResponse> GetPlacementAsync(Guid id);
    Task<PlacementResponse> ConfirmPlacementAsync(Guid id);
    Task<PlacementResponse> CancelPlacementAsync(Guid id, string reason);
    Task<PlacementResponse> AssignSupervisorAsync(Guid id, string supervisorName, string supervisorContact);
    Task<PlacementResponse> StartEvaluationAsync(Guid id);
    Task<PlacementResponse> CompletePlacementAsync(Guid id);

    // Progress entries
    Task<IReadOnlyList<ProgressEntryResponse>> GetProgressEntriesAsync(Guid placementId);
    Task<ProgressEntryResponse> CreateProgressEntryAsync(Guid placementId, ProgressEntryInput input);
    Task<ProgressEntryResponse> UpdateProgressEntryAsync(Guid placementId, Guid entryId, ProgressEntryInput input);
    Task<ProgressEntryResponse> AddFeedbackAsync(Guid placementId, Guid entryId, string feedback);

    // Evaluations
    /// <summary>Returns null when no evaluation exists yet (404).</summary>
    Task<EvaluationResponse?> GetEvaluationAsync(Guid placementId);
    Task<EvaluationResponse> UpsertEvaluationAsync(Guid placementId, EvaluationInput input);

    // Audit
    Task<PagedResponse<AuditLogResponse>> SearchAuditAsync(string? entityType = null, Guid? entityId = null, Guid? actorId = null, int page = 1, int pageSize = 20);
}

/// <summary>Error returned by the API (ApiErrorResponse) or raised by the demo backend with the same shape.</summary>
public class ApiException(int status, string code, string message, IReadOnlyDictionary<string, string[]>? errors = null) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;

    /// <summary>First error for a field, matched case-insensitively (API uses camelCase keys).</summary>
    public string? FieldError(string field)
    {
        if (Errors is null) return null;
        var key = Errors.Keys.FirstOrDefault(k => string.Equals(k, field, StringComparison.OrdinalIgnoreCase));
        return key is null ? null : Errors[key].FirstOrDefault();
    }
}
