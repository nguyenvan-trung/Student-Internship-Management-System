using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Evaluations;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử các luồng biên nâng cao (FR-04, FR-05, FR-06, FR-07):
/// - Rút hồ sơ (Withdraw) và nộp lại
/// - Hết chỉ tiêu khi 2 sinh viên cùng được duyệt vào vị trí chỉ còn 1 suất (409 Conflict)
/// - Sinh viên bị chặn hủy Placement đã InProgress (403 Forbidden)
/// - Đánh giá Fail -> cập nhật lên Pass trước khi Complete + chặn điểm/nhận xét không hợp lệ (400)
/// </summary>
public sealed class EvaluationWithdrawAndConcurrencyFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public EvaluationWithdrawAndConcurrencyFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task StudentWithdrawFromSubmitted_AllowsReapplyingToSameOpportunity()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Withdraw Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Mobile Intern", "Momo", "TP.HCM", "Mobile", "Flutter", "Dart", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // Nộp -> Rút
        var app1 = await (await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Thư lần 1"))).ReadJsonAsync<ApplicationResponse>();
        await studentClient.PostAsync($"/api/v1/applications/{app1.Id}/submit", null);

        var withdrawRes = await studentClient.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/withdraw",
            new WithdrawApplicationRequest("Muốn sửa lại CV rồi nộp lại"));
        Assert.Equal(HttpStatusCode.OK, withdrawRes.StatusCode);
        var withdrawn = await withdrawRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Withdrawn, withdrawn.Status);

        // Nộp lại vào chính vị trí đó -> 201 Created
        var reapplyRes = await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Thư lần 2 đã chỉnh sửa"));
        Assert.Equal(HttpStatusCode.Created, reapplyRes.StatusCode);
    }

    [Fact]
    public async Task QuotaExhaustion_SecondAcceptOnSingleSlotOpportunity_Returns409Conflict()
    {
        using var coordClient = _factory.CreateClient();
        using var student1Client = _factory.CreateClient();
        using var student2Client = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await student1Client.LoginAsAsync("student1@university.edu.vn", "Student@123");
        await student2Client.LoginAsAsync("student2@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Quota 1 Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Single Slot Role", "Shopee", "HN", "IT", "Desc", "Req", Quota: 1)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // Cả 2 SV cùng nộp
        var app1 = await (await student1Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(opp.Id, "SV1"))).ReadJsonAsync<ApplicationResponse>();
        await student1Client.PostAsync($"/api/v1/applications/{app1.Id}/submit", null);

        var app2 = await (await student2Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(opp.Id, "SV2"))).ReadJsonAsync<ApplicationResponse>();
        await student2Client.PostAsync($"/api/v1/applications/{app2.Id}/submit", null);

        // Duyệt SV1 thành công (200), duyệt SV2 vượt chỉ tiêu -> 409 Conflict
        var accept1 = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.OK, accept1.StatusCode);

        var accept2 = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app2.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.Conflict, accept2.StatusCode);
    }

    [Fact]
    public async Task EvaluationFailToPassUpdate_AndStudentBlockedFromCancellingInProgress()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student2@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Eval Edge Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Data Intern", "Grab", "HN", "Data", "SQL", "Python", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        var app = await (await studentClient.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(opp.Id, "Cover"))).ReadJsonAsync<ApplicationResponse>();
        await studentClient.PostAsync($"/api/v1/applications/{app.Id}/submit", null);
        var accepted = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{app.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null)))
            .ReadJsonAsync<ApplicationResponse>();
        var placementId = accepted.CreatedPlacementId!.Value;

        // Xác nhận sang InProgress
        await studentClient.PostAsync($"/api/v1/placements/{placementId}/confirm", null);

        // Sinh viên KHÔNG được tự hủy Placement đã InProgress -> 403 Forbidden
        var studentCancelInProgress = await studentClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/cancel",
            new CancelPlacementRequest("Em muốn tự nghỉ"));
        Assert.Equal(HttpStatusCode.Forbidden, studentCancelInProgress.StatusCode);

        // Chuyển AwaitingEvaluation
        await coordClient.PostAsync($"/api/v1/placements/{placementId}/start-evaluation", null);

        // Điểm ngoài [0..10] hoặc nhận xét < 10 ký tự -> 400 Bad Request
        var invalidScoreRes = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(11m, 8m, 8m, "Nhận xét đủ dài hơn 10 ký tự"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidScoreRes.StatusCode);

        var shortCommentRes = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(8m, 8m, 8m, "Ngắn"));
        Assert.Equal(HttpStatusCode.BadRequest, shortCommentRes.StatusCode);

        // Chấm lần 1: Fail (0.3*4 + 0.5*4 + 0.2*4 = 4.00)
        var failEval = await (await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(4.0m, 4.0m, 4.0m, "Cần bổ sung báo cáo tổng kết thực tập chi tiết hơn.")))
            .ReadJsonAsync<EvaluationResponse>();
        Assert.Equal(4.00m, failEval.TotalScore);
        Assert.Equal(EvaluationOutcome.Fail, failEval.Outcome);

        // Cập nhật lại phiếu đánh giá trước khi chốt Completed: Pass (0.3*6 + 0.5*6 + 0.2*6 = 6.00)
        var passEval = await (await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(6.0m, 6.0m, 6.0m, "Đã bổ sung đầy đủ báo cáo và đạt yêu cầu hoàn thành.")))
            .ReadJsonAsync<EvaluationResponse>();
        Assert.Equal(6.00m, passEval.TotalScore);
        Assert.Equal(EvaluationOutcome.Pass, passEval.Outcome);
    }
}
