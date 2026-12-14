using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Placements;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử luồng nhiều hồ sơ / nhiều lời mời trong cùng 1 kỳ (BR-03, BR-04, BR-05):
/// - Chặn nộp trùng & chặn vượt MaxApplicationsPerStudent
/// - Xác nhận 1 Placement tự động rút các hồ sơ chờ khác và hủy Placement PendingConfirmation khác (kèm hoàn chỉ tiêu)
/// - Từ chối hồ sơ bắt buộc lý do & cho phép nộp lại sau khi Rejected
/// </summary>
public sealed class MultiOfferAutoWithdrawAndQuotaFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public MultiOfferAutoWithdrawAndQuotaFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ConfirmingOnePlacement_AutoWithdrawsPendingApps_AndCancelsOtherOffersReleasingQuota()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;

        // 1. Mở kỳ với giới hạn tối đa 3 hồ sơ / sinh viên
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Multi-Offer 2027", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        // 2. Tạo và công bố 4 vị trí thực tập
        var opp1 = await CreateAndPublishOppAsync(coordClient, period.Id, "Vị trí 1", quota: 2);
        var opp2 = await CreateAndPublishOppAsync(coordClient, period.Id, "Vị trí 2", quota: 2);
        var opp3 = await CreateAndPublishOppAsync(coordClient, period.Id, "Vị trí 3", quota: 2);
        var opp4 = await CreateAndPublishOppAsync(coordClient, period.Id, "Vị trí 4", quota: 2);

        // 3. Sinh viên nộp 3 hồ sơ vào opp1, opp2, opp3
        var app1 = await CreateAndSubmitAppAsync(studentClient, opp1.Id, "Cover letter 1");
        var app2 = await CreateAndSubmitAppAsync(studentClient, opp2.Id, "Cover letter 2");
        var app3 = await CreateAndSubmitAppAsync(studentClient, opp3.Id, "Cover letter 3");

        // Kiểm tra chống nộp trùng cùng 1 vị trí (BR-03 -> 409 Conflict)
        var duplicateRes = await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp1.Id, "Nộp trùng opp1"));
        Assert.Equal(HttpStatusCode.Conflict, duplicateRes.StatusCode);

        // Kiểm tra vượt giới hạn MaxApplicationsPerStudent = 3 (BR-03 -> 409 Conflict)
        var exceedMaxRes = await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp4.Id, "Hồ sơ thứ 4 vượt giới hạn"));
        Assert.Equal(HttpStatusCode.Conflict, exceedMaxRes.StatusCode);

        // 4. Coordinator duyệt Accept cả app1 và app2 (app3 vẫn đang Submitted)
        var accepted1 = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Accept, null))).ReadJsonAsync<ApplicationResponse>();
        var accepted2 = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{app2.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Accept, null))).ReadJsonAsync<ApplicationResponse>();

        var placement1Id = accepted1.CreatedPlacementId!.Value;
        var placement2Id = accepted2.CreatedPlacementId!.Value;

        // Trước khi xác nhận: AcceptedCount của opp2 = 1
        var opp2Before = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp2.Id}")).ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(1, opp2Before.AcceptedCount);

        // 5. Sinh viên xác nhận Placement 1 -> InProgress
        var confirmRes = await studentClient.PostAsync($"/api/v1/placements/{placement1Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);
        var placement1 = await confirmRes.ReadJsonAsync<PlacementResponse>();
        Assert.Equal(PlacementStatus.InProgress, placement1.Status);

        // 6. Xác minh Placement 2 tự động chuyển sang Cancelled VÀ hoàn trả chỉ tiêu cho opp2 (AcceptedCount = 0)
        var placement2 = await (await coordClient.GetAsync($"/api/v1/placements/{placement2Id}")).ReadJsonAsync<PlacementResponse>();
        Assert.Equal(PlacementStatus.Cancelled, placement2.Status);

        var opp2After = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp2.Id}")).ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(0, opp2After.AcceptedCount);

        // 7. Xác minh Hồ sơ 3 (đang Submitted) tự động chuyển sang Withdrawn
        var app3After = await (await studentClient.GetAsync($"/api/v1/applications/{app3.Id}")).ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Withdrawn, app3After.Status);
    }

    [Fact]
    public async Task RejectApplication_RequiresReason_AndAllowsStudentToReapply()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student2@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Reapply 2027", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await CreateAndPublishOppAsync(coordClient, period.Id, "QA Automation Intern", quota: 2);
        var app = await CreateAndSubmitAppAsync(studentClient, opp.Id, "Thư giới thiệu lần 1");

        // Từ chối thiếu lý do -> 400 Bad Request
        var rejectNoReasonRes = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Reject, ""));
        Assert.Equal(HttpStatusCode.BadRequest, rejectNoReasonRes.StatusCode);

        // Từ chối có lý do -> 200 OK (Rejected)
        var rejectOkRes = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Reject, "Cần bổ sung thêm dự án thực tế về kiểm thử API."));
        Assert.Equal(HttpStatusCode.OK, rejectOkRes.StatusCode);
        var rejectedApp = await rejectOkRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Rejected, rejectedApp.Status);

        // BR-03: Sau khi Rejected, sinh viên ĐƯỢC PHÉP nộp lại vào cùng vị trí đó
        var reapplyRes = await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Thư giới thiệu lần 2 đã bổ sung dự án kiểm thử."));
        Assert.Equal(HttpStatusCode.Created, reapplyRes.StatusCode);
    }

    private static async Task<OpportunityResponse> CreateAndPublishOppAsync(HttpClient coordClient, Guid periodId, string title, int quota)
    {
        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(periodId, title, "Tech Corp", "Hà Nội", "IT", "Mô tả", "Yêu cầu", quota)))
            .ReadJsonAsync<OpportunityResponse>();
        return await (await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null))
            .ReadJsonAsync<OpportunityResponse>();
    }

    private static async Task<ApplicationResponse> CreateAndSubmitAppAsync(HttpClient studentClient, Guid oppId, string coverLetter)
    {
        var draft = await (await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(oppId, coverLetter)))
            .ReadJsonAsync<ApplicationResponse>();
        return await (await studentClient.PostAsync($"/api/v1/applications/{draft.Id}/submit", null))
            .ReadJsonAsync<ApplicationResponse>();
    }
}
