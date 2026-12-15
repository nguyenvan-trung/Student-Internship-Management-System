using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using InternHub.Desktop.Models;

namespace InternHub.Desktop.Services;

/// <summary>REST client for the ASP.NET Core API. Adds the bearer token and retries once after /auth/refresh on 401.</summary>
public sealed class HttpInternHubApi : IInternHubApi
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _http;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }

    /// <summary>Raised after a successful token refresh so the session can be persisted.</summary>
    public event Action<AuthTokenResponse>? TokensRefreshed;

    /// <summary>Raised when the refresh token is rejected: the user must log in again.</summary>
    public event Action? SessionExpired;

    public HttpInternHubApi(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/api/v1/"), Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    // ------------------------------------------------------------------ plumbing

    private static string Q(params (string Key, object? Value)[] values)
    {
        var parts = values
            .Where(v => v.Value is not null && v.Value.ToString() != "")
            .Select(v => $"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(v.Value switch
            {
                bool b => b ? "true" : "false",
                DateTimeOffset d => d.ToString("O"),
                _ => v.Value!.ToString()!,
            })}");
        var s = string.Join("&", parts);
        return s.Length == 0 ? "" : "?" + s;
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null, bool auth = true)
    {
        var res = await RawAsync(method, path, body, auth);
        if (res.StatusCode == HttpStatusCode.Unauthorized && auth && RefreshToken is not null)
        {
            if (await TryRefreshAsync()) res = await RawAsync(method, path, body, auth);
            else SessionExpired?.Invoke();
        }
        return await ReadAsync<T>(res);
    }

    private async Task<HttpResponseMessage> RawAsync(HttpMethod method, string path, object? body, bool auth)
    {
        using var req = new HttpRequestMessage(method, path.TrimStart('/'));
        if (body is not null) req.Content = JsonContent.Create(body, body.GetType(), options: Json);
        if (auth && AccessToken is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        try
        {
            return await _http.SendAsync(req);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(0, "network_error", "Không kết nối được máy chủ. Kiểm tra địa chỉ API hoặc mạng rồi thử lại.");
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode)
        {
            if (res.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default!;
            return (await res.Content.ReadFromJsonAsync<T>(Json))!;
        }

        ApiErrorResponse? err = null;
        try
        {
            err = await res.Content.ReadFromJsonAsync<ApiErrorResponse>(Json);
        }
        catch
        {
            // Body was not an ApiErrorResponse.
        }
        var status = (int)res.StatusCode;
        throw new ApiException(status, err?.Code ?? $"http_{status}", err?.Message ?? DefaultMessage(status), err?.Errors);
    }

    private static string DefaultMessage(int status) => status switch
    {
        401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
        403 => "Bạn không có quyền thực hiện thao tác này.",
        404 => "Không tìm thấy dữ liệu.",
        409 => "Trạng thái đã thay đổi. Hãy tải lại rồi thử lại.",
        _ => "Đã có lỗi xảy ra. Vui lòng thử lại.",
    };

    private async Task<bool> TryRefreshAsync()
    {
        var used = RefreshToken;
        await _refreshLock.WaitAsync();
        try
        {
            if (RefreshToken != used) return true; // another request refreshed already
            var res = await RawAsync(HttpMethod.Post, "auth/refresh", new { refreshToken = RefreshToken }, false);
            if (!res.IsSuccessStatusCode) return false;
            var t = (await res.Content.ReadFromJsonAsync<AuthTokenResponse>(Json))!;
            AccessToken = t.AccessToken;
            RefreshToken = t.RefreshToken;
            TokensRefreshed?.Invoke(t);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private Task<T> Get<T>(string path) => SendAsync<T>(HttpMethod.Get, path);
    private Task<T> Post<T>(string path, object? body = null) => SendAsync<T>(HttpMethod.Post, path, body ?? new { });
    private Task<T> Put<T>(string path, object body) => SendAsync<T>(HttpMethod.Put, path, body);

    // ------------------------------------------------------------------ endpoints

    public async Task<AuthTokenResponse> LoginAsync(string email, string password)
    {
        var t = await SendAsync<AuthTokenResponse>(HttpMethod.Post, "auth/login", new { email, password }, auth: false);
        AccessToken = t.AccessToken;
        RefreshToken = t.RefreshToken;
        return t;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        await SendAsync<object>(HttpMethod.Post, "auth/logout", new { refreshToken });
        AccessToken = null;
        RefreshToken = null;
    }

    public Task<AuthUser> GetMeAsync() => Get<AuthUser>("users/me");

    public Task<PagedResponse<UserResponse>> GetUsersAsync(UserRole? role = null, bool? isActive = null, int page = 1, int pageSize = 20) =>
        Get<PagedResponse<UserResponse>>("users" + Q(("role", role), ("isActive", isActive), ("page", page), ("pageSize", pageSize)));

    public Task<UserResponse> CreateUserAsync(CreateUserRequest request) => Post<UserResponse>("users", request);

    public Task<UserResponse> SetUserStatusAsync(Guid id, bool isActive, string? reason) =>
        SendAsync<UserResponse>(HttpMethod.Patch, $"users/{id}/status", new { isActive, reason });

    public Task<IReadOnlyList<PeriodResponse>> GetPeriodsAsync(PeriodStatus? status = null) =>
        Get<IReadOnlyList<PeriodResponse>>("internship-periods" + Q(("status", status)));

    public Task<PeriodResponse> GetPeriodAsync(Guid id) => Get<PeriodResponse>($"internship-periods/{id}");
    public Task<PeriodResponse> CreatePeriodAsync(PeriodInput input) => Post<PeriodResponse>("internship-periods", input);
    public Task<PeriodResponse> UpdatePeriodAsync(Guid id, PeriodInput input) => Put<PeriodResponse>($"internship-periods/{id}", input);
    public Task<PeriodResponse> OpenPeriodAsync(Guid id) => Post<PeriodResponse>($"internship-periods/{id}/open");
    public Task<PeriodResponse> ClosePeriodAsync(Guid id) => Post<PeriodResponse>($"internship-periods/{id}/close");
    public Task<PeriodResponse> ArchivePeriodAsync(Guid id) => Post<PeriodResponse>($"internship-periods/{id}/archive");

    public Task<PeriodResponse> ExtendDeadlineAsync(Guid id, DateTimeOffset newDeadlineUtc, string reason) =>
        Post<PeriodResponse>($"internship-periods/{id}/extend-deadline", new { newDeadlineUtc, reason });

    public Task<PagedResponse<OpportunityResponse>> SearchOpportunitiesAsync(OpportunitySearch s) =>
        Get<PagedResponse<OpportunityResponse>>("opportunities" + Q(
            ("keyword", s.Keyword), ("periodId", s.PeriodId), ("location", s.Location), ("field", s.Field),
            ("status", s.Status), ("onlyAvailable", s.OnlyAvailable), ("page", s.Page), ("pageSize", s.PageSize)));

    public Task<OpportunityResponse> GetOpportunityAsync(Guid id) => Get<OpportunityResponse>($"opportunities/{id}");
    public Task<OpportunityResponse> CreateOpportunityAsync(OpportunityCreateInput input) => Post<OpportunityResponse>("opportunities", input);
    public Task<OpportunityResponse> UpdateOpportunityAsync(Guid id, OpportunityInput input) => Put<OpportunityResponse>($"opportunities/{id}", input);
    public Task<OpportunityResponse> PublishOpportunityAsync(Guid id) => Post<OpportunityResponse>($"opportunities/{id}/publish");
    public Task<OpportunityResponse> CloseOpportunityAsync(Guid id) => Post<OpportunityResponse>($"opportunities/{id}/close");

    public Task<PagedResponse<ApplicationResponse>> GetApplicationsAsync(
        Guid? periodId = null, Guid? opportunityId = null, ApplicationStatus? status = null, int page = 1, int pageSize = 20) =>
        Get<PagedResponse<ApplicationResponse>>("applications" + Q(
            ("periodId", periodId), ("opportunityId", opportunityId), ("status", status), ("page", page), ("pageSize", pageSize)));

    public Task<ApplicationResponse> GetApplicationAsync(Guid id) => Get<ApplicationResponse>($"applications/{id}");

    public Task<ApplicationResponse> CreateApplicationAsync(Guid opportunityId, string coverLetter) =>
        Post<ApplicationResponse>("applications", new { opportunityId, coverLetter });

    public Task<ApplicationResponse> UpdateApplicationAsync(Guid id, string coverLetter) =>
        Put<ApplicationResponse>($"applications/{id}", new { coverLetter });

    public Task<ApplicationResponse> SubmitApplicationAsync(Guid id) => Post<ApplicationResponse>($"applications/{id}/submit");
    public Task<ApplicationResponse> WithdrawApplicationAsync(Guid id, string? reason) => Post<ApplicationResponse>($"applications/{id}/withdraw", new { reason });
    public Task<ApplicationResponse> StartReviewAsync(Guid id) => Post<ApplicationResponse>($"applications/{id}/start-review");

    public Task<ApplicationResponse> ReviewApplicationAsync(Guid id, ReviewDecision decision, string? reason) =>
        Post<ApplicationResponse>($"applications/{id}/review", new { decision, reason });

    public Task<PagedResponse<PlacementResponse>> GetPlacementsAsync(Guid? periodId = null, PlacementStatus? status = null, int page = 1, int pageSize = 20) =>
        Get<PagedResponse<PlacementResponse>>("placements" + Q(("periodId", periodId), ("status", status), ("page", page), ("pageSize", pageSize)));

    public Task<PlacementResponse> GetPlacementAsync(Guid id) => Get<PlacementResponse>($"placements/{id}");
    public Task<PlacementResponse> ConfirmPlacementAsync(Guid id) => Post<PlacementResponse>($"placements/{id}/confirm");
    public Task<PlacementResponse> CancelPlacementAsync(Guid id, string reason) => Post<PlacementResponse>($"placements/{id}/cancel", new { reason });

    public Task<PlacementResponse> AssignSupervisorAsync(Guid id, string supervisorName, string supervisorContact) =>
        Put<PlacementResponse>($"placements/{id}/supervisor", new { supervisorName, supervisorContact });

    public Task<PlacementResponse> StartEvaluationAsync(Guid id) => Post<PlacementResponse>($"placements/{id}/start-evaluation");
    public Task<PlacementResponse> CompletePlacementAsync(Guid id) => Post<PlacementResponse>($"placements/{id}/complete");

    public Task<IReadOnlyList<ProgressEntryResponse>> GetProgressEntriesAsync(Guid placementId) =>
        Get<IReadOnlyList<ProgressEntryResponse>>($"placements/{placementId}/progress-entries");

    public Task<ProgressEntryResponse> CreateProgressEntryAsync(Guid placementId, ProgressEntryInput input) =>
        Post<ProgressEntryResponse>($"placements/{placementId}/progress-entries", input);

    public Task<ProgressEntryResponse> UpdateProgressEntryAsync(Guid placementId, Guid entryId, ProgressEntryInput input) =>
        Put<ProgressEntryResponse>($"placements/{placementId}/progress-entries/{entryId}", input);

    public Task<ProgressEntryResponse> AddFeedbackAsync(Guid placementId, Guid entryId, string feedback) =>
        Post<ProgressEntryResponse>($"placements/{placementId}/progress-entries/{entryId}/feedback", new { feedback });

    public async Task<EvaluationResponse?> GetEvaluationAsync(Guid placementId)
    {
        try
        {
            return await Get<EvaluationResponse>($"placements/{placementId}/evaluation");
        }
        catch (ApiException e) when (e.Status == 404)
        {
            return null;
        }
    }

    public Task<EvaluationResponse> UpsertEvaluationAsync(Guid placementId, EvaluationInput input) =>
        Put<EvaluationResponse>($"placements/{placementId}/evaluation", input);

    public Task<PagedResponse<AuditLogResponse>> SearchAuditAsync(string? entityType = null, Guid? entityId = null, Guid? actorId = null, int page = 1, int pageSize = 20) =>
        Get<PagedResponse<AuditLogResponse>>("audit-logs" + Q(
            ("entityType", entityType), ("entityId", entityId), ("actorId", actorId), ("page", page), ("pageSize", pageSize)));
}
