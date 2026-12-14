using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Opportunities;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử mốc thời gian (FakeClock), gia hạn hạn nộp, chặn Archive khi còn việc chưa xong,
/// chặn giảm Quota < AcceptedCount và quy tắc hoàn chỉ tiêu khi hủy Placement (PendingConfirmation vs InProgress).
/// </summary>
public sealed class DeadlineAndStateMachineGuardFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public DeadlineAndStateMachineGuardFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DeadlineExpiration_BlocksSubmit_UntilCoordinatorExtendsDeadline()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var baseTime = _factory.Clock.UtcNow;

        // Mở kỳ với hạn nộp sau 5 ngày
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Deadline Test", baseTime.AddDays(-1), baseTime.AddDays(60), baseTime.AddDays(5), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Deadline Opp", "Company A", "HN", "IT", "Desc", "Req", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // Sinh viên tạo bản nháp trước hạn
        var draft = await (await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Thư giới thiệu chuẩn bị nộp")))
            .ReadJsonAsync<ApplicationResponse>();

        // Tua đồng hồ qua hạn nộp (tiến thêm 6 ngày)
        _factory.Clock.AdvanceDays(6);

        // Nộp hồ sơ khi đã quá hạn -> 409 Conflict
        var lateSubmitRes = await studentClient.PostAsync($"/api/v1/applications/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, lateSubmitRes.StatusCode);

        // Coordinator gia hạn thêm hạn nộp (thêm 10 ngày tính từ baseTime)
        var extendRes = await coordClient.PostAsJsonAsync($"/api/v1/internship-periods/{period.Id}/extend-deadline",
            new ExtendDeadlineRequest(baseTime.AddDays(10), "Gia hạn hỗ trợ sinh viên nộp bổ sung"));
        Assert.Equal(HttpStatusCode.OK, extendRes.StatusCode);

        // Sau khi gia hạn, sinh viên nộp lại thành công -> 200 OK
        var submitAfterExtendRes = await studentClient.PostAsync($"/api/v1/applications/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitAfterExtendRes.StatusCode);

        // Coordinator đóng kỳ (Closed) nhưng còn hồ sơ Submitted -> chặn Archive (409 Conflict)
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/close", null);
        var prematureArchiveRes = await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/archive", null);
        Assert.Equal(HttpStatusCode.Conflict, prematureArchiveRes.StatusCode);
    }

    [Fact]
    public async Task CancelPlacement_ReleasesSlotOnlyFromPendingConfirmation_NotFromInProgress()
    {
        using var coordClient = _factory.CreateClient();
        using var student1Client = _factory.CreateClient();
        using var student2Client = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await student1Client.LoginAsAsync("student1@university.edu.vn", "Student@123");
        await student2Client.LoginAsAsync("student2@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Quota Cancel Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        // Vị trí có Quota = 2
        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Quota Cancel Opp", "Company B", "HN", "IT", "Desc", "Req", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // SV 1 và SV 2 cùng nộp và được Accept -> AcceptedCount = 2, Opportunity tự Closed
        var p1Id = await ApplyAndAcceptAsync(student1Client, coordClient, opp.Id);
        var p2Id = await ApplyAndAcceptAsync(student2Client, coordClient, opp.Id);

        var oppFull = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp.Id}")).ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(2, oppFull.AcceptedCount);
        Assert.Equal(InternshipOpportunityStatus.Closed, oppFull.Status);

        // Chặn giảm Quota < AcceptedCount (1 < 2 -> 409 Conflict)
        var reduceQuotaRes = await coordClient.PutAsJsonAsync($"/api/v1/opportunities/{opp.Id}",
            new UpdateOpportunityRequest(opp.Title, opp.Organization, opp.Location, opp.Field, opp.Description, opp.Requirements, Quota: 1));
        Assert.Equal(HttpStatusCode.Conflict, reduceQuotaRes.StatusCode);

        // SV 1 hủy khi đang PendingConfirmation -> HOÀN chỉ tiêu (AcceptedCount giảm từ 2 -> 1)
        var cancelP1Res = await student1Client.PostAsJsonAsync($"/api/v1/placements/{p1Id}/cancel",
            new CancelPlacementRequest("Em chọn nơi thực tập khác phù hợp hơn"));
        Assert.Equal(HttpStatusCode.OK, cancelP1Res.StatusCode);

        var oppAfterPendingCancel = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp.Id}")).ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(1, oppAfterPendingCancel.AcceptedCount);

        // SV 2 xác nhận (InProgress), sau đó Coordinator hủy giữa chừng -> KHÔNG hoàn chỉ tiêu (AcceptedCount giữ nguyên 1)
        await student2Client.PostAsync($"/api/v1/placements/{p2Id}/confirm", null);
        var cancelP2Res = await coordClient.PostAsJsonAsync($"/api/v1/placements/{p2Id}/cancel",
            new CancelPlacementRequest("Sinh viên tự ý nghỉ thực tập giữa chừng"));
        Assert.Equal(HttpStatusCode.OK, cancelP2Res.StatusCode);

        var oppAfterInProgressCancel = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp.Id}")).ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(1, oppAfterInProgressCancel.AcceptedCount);
    }

    private static async Task<Guid> ApplyAndAcceptAsync(HttpClient studentClient, HttpClient coordClient, Guid oppId)
    {
        var draft = await (await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(oppId, "Cover letter"))).ReadJsonAsync<ApplicationResponse>();
        await studentClient.PostAsync($"/api/v1/applications/{draft.Id}/submit", null);
        var accepted = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{draft.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Accept, null))).ReadJsonAsync<ApplicationResponse>();
        return accepted.CreatedPlacementId!.Value;
    }
}
