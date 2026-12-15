using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>TEMP stub — replaced by the in-memory demo backend.</summary>
public sealed class DemoInternHubApi : IInternHubApi
{
    public Task<AuthTokenResponse> LoginAsync(string email, string password) => throw new NotImplementedException();
    public Task LogoutAsync(string refreshToken) => throw new NotImplementedException();
    public Task<AuthUser> GetMeAsync() => throw new NotImplementedException();
    public Task<PagedResponse<UserResponse>> GetUsersAsync(UserRole? role = null, bool? isActive = null, int page = 1, int pageSize = 20) => throw new NotImplementedException();
    public Task<UserResponse> CreateUserAsync(CreateUserRequest request) => throw new NotImplementedException();
    public Task<UserResponse> SetUserStatusAsync(Guid id, bool isActive, string? reason) => throw new NotImplementedException();
    public Task<IReadOnlyList<PeriodResponse>> GetPeriodsAsync(PeriodStatus? status = null) => throw new NotImplementedException();
    public Task<PeriodResponse> GetPeriodAsync(Guid id) => throw new NotImplementedException();
    public Task<PeriodResponse> CreatePeriodAsync(PeriodInput input) => throw new NotImplementedException();
    public Task<PeriodResponse> UpdatePeriodAsync(Guid id, PeriodInput input) => throw new NotImplementedException();
    public Task<PeriodResponse> OpenPeriodAsync(Guid id) => throw new NotImplementedException();
    public Task<PeriodResponse> ClosePeriodAsync(Guid id) => throw new NotImplementedException();
    public Task<PeriodResponse> ArchivePeriodAsync(Guid id) => throw new NotImplementedException();
    public Task<PeriodResponse> ExtendDeadlineAsync(Guid id, DateTimeOffset newDeadlineUtc, string reason) => throw new NotImplementedException();
    public Task<PagedResponse<OpportunityResponse>> SearchOpportunitiesAsync(OpportunitySearch search) => throw new NotImplementedException();
    public Task<OpportunityResponse> GetOpportunityAsync(Guid id) => throw new NotImplementedException();
    public Task<OpportunityResponse> CreateOpportunityAsync(OpportunityCreateInput input) => throw new NotImplementedException();
    public Task<OpportunityResponse> UpdateOpportunityAsync(Guid id, OpportunityInput input) => throw new NotImplementedException();
    public Task<OpportunityResponse> PublishOpportunityAsync(Guid id) => throw new NotImplementedException();
    public Task<OpportunityResponse> CloseOpportunityAsync(Guid id) => throw new NotImplementedException();
    public Task<PagedResponse<ApplicationResponse>> GetApplicationsAsync(Guid? periodId = null, Guid? opportunityId = null, ApplicationStatus? status = null, int page = 1, int pageSize = 20) => throw new NotImplementedException();
    public Task<ApplicationResponse> GetApplicationAsync(Guid id) => throw new NotImplementedException();
    public Task<ApplicationResponse> CreateApplicationAsync(Guid opportunityId, string coverLetter) => throw new NotImplementedException();
    public Task<ApplicationResponse> UpdateApplicationAsync(Guid id, string coverLetter) => throw new NotImplementedException();
    public Task<ApplicationResponse> SubmitApplicationAsync(Guid id) => throw new NotImplementedException();
    public Task<ApplicationResponse> WithdrawApplicationAsync(Guid id, string? reason) => throw new NotImplementedException();
    public Task<ApplicationResponse> StartReviewAsync(Guid id) => throw new NotImplementedException();
    public Task<ApplicationResponse> ReviewApplicationAsync(Guid id, ReviewDecision decision, string? reason) => throw new NotImplementedException();
    public Task<PagedResponse<PlacementResponse>> GetPlacementsAsync(Guid? periodId = null, PlacementStatus? status = null, int page = 1, int pageSize = 20) => throw new NotImplementedException();
    public Task<PlacementResponse> GetPlacementAsync(Guid id) => throw new NotImplementedException();
    public Task<PlacementResponse> ConfirmPlacementAsync(Guid id) => throw new NotImplementedException();
    public Task<PlacementResponse> CancelPlacementAsync(Guid id, string reason) => throw new NotImplementedException();
    public Task<PlacementResponse> AssignSupervisorAsync(Guid id, string supervisorName, string supervisorContact) => throw new NotImplementedException();
    public Task<PlacementResponse> StartEvaluationAsync(Guid id) => throw new NotImplementedException();
    public Task<PlacementResponse> CompletePlacementAsync(Guid id) => throw new NotImplementedException();
    public Task<IReadOnlyList<ProgressEntryResponse>> GetProgressEntriesAsync(Guid placementId) => throw new NotImplementedException();
    public Task<ProgressEntryResponse> CreateProgressEntryAsync(Guid placementId, ProgressEntryInput input) => throw new NotImplementedException();
    public Task<ProgressEntryResponse> UpdateProgressEntryAsync(Guid placementId, Guid entryId, ProgressEntryInput input) => throw new NotImplementedException();
    public Task<ProgressEntryResponse> AddFeedbackAsync(Guid placementId, Guid entryId, string feedback) => throw new NotImplementedException();
    public Task<EvaluationResponse?> GetEvaluationAsync(Guid placementId) => throw new NotImplementedException();
    public Task<EvaluationResponse> UpsertEvaluationAsync(Guid placementId, EvaluationInput input) => throw new NotImplementedException();
    public Task<PagedResponse<AuditLogResponse>> SearchAuditAsync(string? entityType = null, Guid? entityId = null, Guid? actorId = null, int page = 1, int pageSize = 20) => throw new NotImplementedException();
}
