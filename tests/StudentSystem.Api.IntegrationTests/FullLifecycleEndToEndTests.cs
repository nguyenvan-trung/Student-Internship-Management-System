using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử tích hợp toàn luồng (End-to-End) từ lúc Admin tạo tài khoản,
/// Coordinator mở kỳ và công bố vị trí, Sinh viên ứng tuyển 2 bước, duyệt hồ sơ,
/// xác nhận đợt thực tập, ghi nhật ký + phản hồi, đánh giá cuối kỳ, chốt hoàn tất,
/// đóng/lưu trữ kỳ và kiểm tra nhật ký truy vết AuditLog.
/// </summary>
public sealed class FullLifecycleEndToEndTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public FullLifecycleEndToEndTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CompleteInternshipLifecycle_FromAdminCreateUserToArchivedPeriod_SucceedsEndToEnd()
    {
        using var adminClient = _factory.CreateClient();
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        // =========================================================================
        // BƯỚC 1: Admin đăng nhập & tạo tài khoản Sinh viên mới
        // =========================================================================
        await adminClient.LoginAsAsync("admin@university.edu.vn", "Admin@123");

        var newStudentEmail = $"e2e.student.{Guid.NewGuid():N}@university.edu.vn";
        var createUserRes = await adminClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            newStudentEmail,
            "Lê Minh Khoa (E2E)",
            "Student@123",
            UserRole.Student));
        Assert.Equal(HttpStatusCode.Created, createUserRes.StatusCode);
        var createdStudent = await createUserRes.ReadJsonAsync<UserResponse>();
        Assert.Equal(UserRole.Student, createdStudent.Role);
        Assert.True(createdStudent.IsActive);

        // Sinh viên mới đăng nhập và kiểm tra thông tin cá nhân /users/me
        await studentClient.LoginAsAsync(newStudentEmail, "Student@123");
        var meRes = await studentClient.GetAsync("/api/v1/users/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = await meRes.ReadJsonAsync<UserResponse>();
        Assert.Equal(createdStudent.Id, me.Id);

        // =========================================================================
        // BƯỚC 2: Coordinator tạo Kỳ thực tập (Draft -> Update -> Open -> ExtendDeadline)
        // =========================================================================
        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");

        var now = _factory.Clock.UtcNow;
        var createPeriodRes = await coordClient.PostAsJsonAsync("/api/v1/internship-periods", new CreatePeriodRequest(
            "Kỳ Thực tập E2E 2027",
            now.AddDays(-1),
            now.AddDays(90),
            now.AddDays(15),
            MaxApplicationsPerStudent: 3));
        Assert.Equal(HttpStatusCode.Created, createPeriodRes.StatusCode);
        var period = await createPeriodRes.ReadJsonAsync<PeriodResponse>();
        Assert.Equal(InternshipPeriodStatus.Draft, period.Status);

        // Chỉnh sửa kỳ khi còn Draft
        var updatePeriodRes = await coordClient.PutAsJsonAsync($"/api/v1/internship-periods/{period.Id}", new UpdatePeriodRequest(
            "Kỳ Thực tập E2E 2027 (Cập nhật)",
            now.AddDays(-1),
            now.AddDays(90),
            now.AddDays(20),
            MaxApplicationsPerStudent: 3));
        Assert.Equal(HttpStatusCode.OK, updatePeriodRes.StatusCode);

        // Mở kỳ (Draft -> Open)
        var openPeriodRes = await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);
        Assert.Equal(HttpStatusCode.OK, openPeriodRes.StatusCode);
        period = await openPeriodRes.ReadJsonAsync<PeriodResponse>();
        Assert.Equal(InternshipPeriodStatus.Open, period.Status);

        // Gia hạn hạn nộp kèm lý do
        var extendRes = await coordClient.PostAsJsonAsync($"/api/v1/internship-periods/{period.Id}/extend-deadline",
            new ExtendDeadlineRequest(now.AddDays(25), "Gia hạn thêm 5 ngày do nghỉ lễ"));
        Assert.Equal(HttpStatusCode.OK, extendRes.StatusCode);

        // =========================================================================
        // BƯỚC 3: Coordinator tạo & công bố Vị trí thực tập (Quota = 1)
        // =========================================================================
        var createOppRes = await coordClient.PostAsJsonAsync("/api/v1/opportunities", new CreateOpportunityRequest(
            period.Id,
            "Backend .NET Intern (E2E)",
            "VNG Corporation",
            "TP.HCM",
            "Backend",
            "Phát triển hệ thống microservices .NET",
            "C#, ASP.NET Core, SQL",
            Quota: 1));
        Assert.Equal(HttpStatusCode.Created, createOppRes.StatusCode);
        var opportunity = await createOppRes.ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(InternshipOpportunityStatus.Draft, opportunity.Status);

        // Sinh viên chưa thể xem vị trí ở trạng thái Draft (403 Forbidden)
        var draftOppForStudent = await studentClient.GetAsync($"/api/v1/opportunities/{opportunity.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, draftOppForStudent.StatusCode);

        // Coordinator công bố vị trí (Draft -> Published)
        var publishOppRes = await coordClient.PostAsync($"/api/v1/opportunities/{opportunity.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishOppRes.StatusCode);
        opportunity = await publishOppRes.ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(InternshipOpportunityStatus.Published, opportunity.Status);
        Assert.Equal(1, opportunity.RemainingSlots);

        // =========================================================================
        // BƯỚC 4: Sinh viên tìm vị trí & Ứng tuyển 2 bước (Draft -> Edit -> Submit)
        // =========================================================================
        var searchRes = await studentClient.GetAsync($"/api/v1/opportunities?periodId={period.Id}&keyword=Backend");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var searchResult = await searchRes.ReadJsonAsync<PagedResponse<OpportunityResponse>>();
        Assert.Contains(searchResult.Items, x => x.Id == opportunity.Id);

        // Tạo nháp (Draft)
        var createAppRes = await studentClient.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(
            opportunity.Id,
            "Bản nháp thư giới thiệu ban đầu"));
        Assert.Equal(HttpStatusCode.Created, createAppRes.StatusCode);
        var application = await createAppRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Draft, application.Status);

        // Sửa nháp
        var updateAppRes = await studentClient.PutAsJsonAsync($"/api/v1/applications/{application.Id}",
            new UpdateApplicationRequest("Thư giới thiệu hoàn chỉnh: Em có kinh nghiệm ASP.NET Core & PostgreSQL."));
        Assert.Equal(HttpStatusCode.OK, updateAppRes.StatusCode);

        // Nộp chính thức (Draft -> Submitted)
        var submitAppRes = await studentClient.PostAsync($"/api/v1/applications/{application.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitAppRes.StatusCode);
        application = await submitAppRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Submitted, application.Status);
        Assert.NotNull(application.SubmittedAtUtc);

        // Không được sửa hồ sơ sau khi đã nộp (409 Conflict)
        var editAfterSubmitRes = await studentClient.PutAsJsonAsync($"/api/v1/applications/{application.Id}",
            new UpdateApplicationRequest("Cố tình sửa sau khi nộp"));
        Assert.Equal(HttpStatusCode.Conflict, editAfterSubmitRes.StatusCode);

        // =========================================================================
        // BƯỚC 5: Coordinator xét duyệt (Submitted -> UnderReview -> Accepted)
        // =========================================================================
        var startReviewRes = await coordClient.PostAsync($"/api/v1/applications/{application.Id}/start-review", null);
        Assert.Equal(HttpStatusCode.OK, startReviewRes.StatusCode);
        application = await startReviewRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.UnderReview, application.Status);

        var acceptRes = await coordClient.PostAsJsonAsync($"/api/v1/applications/{application.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Accept, "Hồ sơ phù hợp yêu cầu"));
        Assert.Equal(HttpStatusCode.OK, acceptRes.StatusCode);
        application = await acceptRes.ReadJsonAsync<ApplicationResponse>();
        Assert.Equal(ApplicationStatus.Accepted, application.Status);
        Assert.NotNull(application.CreatedPlacementId);
        var placementId = application.CreatedPlacementId!.Value;

        // Xác minh vị trí tự động đóng khi AcceptedCount == Quota (1/1)
        var oppAfterAccept = await (await coordClient.GetAsync($"/api/v1/opportunities/{opportunity.Id}"))
            .ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(1, oppAfterAccept.AcceptedCount);
        Assert.Equal(0, oppAfterAccept.RemainingSlots);
        Assert.Equal(InternshipOpportunityStatus.Closed, oppAfterAccept.Status);

        // =========================================================================
        // BƯỚC 6: Sinh viên xác nhận Đợt thực tập, Coordinator gán Mentor, Nhật ký tiến độ
        // =========================================================================
        var confirmRes = await studentClient.PostAsync($"/api/v1/placements/{placementId}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);
        var placement = await confirmRes.ReadJsonAsync<PlacementResponse>();
        Assert.Equal(PlacementStatus.InProgress, placement.Status);
        Assert.NotNull(placement.ConfirmedAtUtc);

        // Coordinator phân công người hướng dẫn
        var assignSupRes = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/supervisor",
            new AssignSupervisorRequest("Nguyễn Văn Hùng", "hung.nv@vng.com.vn"));
        Assert.Equal(HttpStatusCode.OK, assignSupRes.StatusCode);
        placement = await assignSupRes.ReadJsonAsync<PlacementResponse>();
        Assert.Equal("Nguyễn Văn Hùng", placement.SupervisorName);

        // Sinh viên tạo nhật ký tiến độ
        var createEntryRes = await studentClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries",
            new CreateProgressEntryRequest(new DateOnly(2027, 2, 1), "Tìm hiểu kiến trúc dự án và dựng môi trường", 8m));
        Assert.Equal(HttpStatusCode.Created, createEntryRes.StatusCode);
        var entry = await createEntryRes.ReadJsonAsync<ProgressEntryResponse>();

        // Sinh viên sửa nhật ký khi chưa có phản hồi -> 200 OK
        var updateEntryRes = await studentClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries/{entry.Id}",
            new UpdateProgressEntryRequest(new DateOnly(2027, 2, 1), "Hoàn thành dựng môi trường & viết API đầu tiên", 8.5m));
        Assert.Equal(HttpStatusCode.OK, updateEntryRes.StatusCode);

        // Coordinator phản hồi nhật ký
        var feedbackRes = await coordClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries/{entry.Id}/feedback",
            new AddProgressFeedbackRequest("Tiến độ rất tốt, tiếp tục phát huy!"));
        Assert.Equal(HttpStatusCode.OK, feedbackRes.StatusCode);
        entry = await feedbackRes.ReadJsonAsync<ProgressEntryResponse>();
        Assert.NotNull(entry.FeedbackAtUtc);

        // Sau khi có phản hồi, Sinh viên KHÔNG được sửa nhật ký nữa (409 Conflict)
        var editAfterFeedbackRes = await studentClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries/{entry.Id}",
            new UpdateProgressEntryRequest(new DateOnly(2027, 2, 1), "Cố sửa sau phản hồi", 7m));
        Assert.Equal(HttpStatusCode.Conflict, editAfterFeedbackRes.StatusCode);

        // =========================================================================
        // BƯỚC 7: Đánh giá cuối kỳ (Server tính điểm) & Chốt hoàn tất (Completed)
        // =========================================================================
        var startEvalRes = await coordClient.PostAsync($"/api/v1/placements/{placementId}/start-evaluation", null);
        Assert.Equal(HttpStatusCode.OK, startEvalRes.StatusCode);
        placement = await startEvalRes.ReadJsonAsync<PlacementResponse>();
        Assert.Equal(PlacementStatus.AwaitingEvaluation, placement.Status);

        // Không được thêm nhật ký khi đã sang AwaitingEvaluation (409 Conflict)
        var addEntryAfterEvalRes = await studentClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries",
            new CreateProgressEntryRequest(new DateOnly(2027, 3, 1), "Thêm nhật ký muộn", 4m));
        Assert.Equal(HttpStatusCode.Conflict, addEntryAfterEvalRes.StatusCode);

        // Không được chốt Completed khi chưa có Phiếu đánh giá (409 Conflict)
        var prematureCompleteRes = await coordClient.PostAsync($"/api/v1/placements/{placementId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, prematureCompleteRes.StatusCode);

        // Coordinator gửi Phiếu đánh giá: 0.3*8.5 + 0.5*8.0 + 0.2*9.0 = 2.55 + 4.00 + 1.80 = 8.35 (Pass)
        var upsertEvalRes = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(8.5m, 8.0m, 9.0m, "Sinh viên có thái độ tốt, hoàn thành xuất sắc công việc được giao."));
        Assert.Equal(HttpStatusCode.OK, upsertEvalRes.StatusCode);
        var evaluation = await upsertEvalRes.ReadJsonAsync<EvaluationResponse>();
        Assert.Equal(8.35m, evaluation.TotalScore);
        Assert.Equal(EvaluationOutcome.Pass, evaluation.Outcome);

        // Sinh viên CHƯA được xem phiếu đánh giá trước khi Coordinator chốt Completed (403 Forbidden)
        var studentEvalBeforeComplete = await studentClient.GetAsync($"/api/v1/placements/{placementId}/evaluation");
        Assert.Equal(HttpStatusCode.Forbidden, studentEvalBeforeComplete.StatusCode);

        // Coordinator chốt hoàn tất (AwaitingEvaluation -> Completed)
        var completeRes = await coordClient.PostAsync($"/api/v1/placements/{placementId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeRes.StatusCode);
        placement = await completeRes.ReadJsonAsync<PlacementResponse>();
        Assert.Equal(PlacementStatus.Completed, placement.Status);
        Assert.NotNull(placement.CompletedAtUtc);

        // Khóa sửa phiếu đánh giá sau khi Completed (409 Conflict)
        var editEvalAfterComplete = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(10m, 10m, 10m, "Cố tình sửa điểm sau khi đã chốt hoàn tất"));
        Assert.Equal(HttpStatusCode.Conflict, editEvalAfterComplete.StatusCode);

        // Sinh viên xem được kết quả cuối cùng sau khi Completed (200 OK)
        var studentEvalAfterComplete = await studentClient.GetAsync($"/api/v1/placements/{placementId}/evaluation");
        Assert.Equal(HttpStatusCode.OK, studentEvalAfterComplete.StatusCode);
        var finalEval = await studentEvalAfterComplete.ReadJsonAsync<EvaluationResponse>();
        Assert.Equal(8.35m, finalEval.TotalScore);
        Assert.Equal(EvaluationOutcome.Pass, finalEval.Outcome);

        // =========================================================================
        // BƯỚC 8: Đóng kỳ (Closed) -> Lưu trữ kỳ (Archived) & Kiểm tra AuditLogs
        // =========================================================================
        var closePeriodRes = await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/close", null);
        Assert.Equal(HttpStatusCode.OK, closePeriodRes.StatusCode);

        var archivePeriodRes = await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/archive", null);
        Assert.Equal(HttpStatusCode.OK, archivePeriodRes.StatusCode);
        period = await archivePeriodRes.ReadJsonAsync<PeriodResponse>();
        Assert.Equal(InternshipPeriodStatus.Archived, period.Status);

        // Kiểm tra AuditLogs đã ghi đầy đủ chuỗi thao tác của Placement và Period
        var auditRes = await adminClient.GetAsync($"/api/v1/audit-logs?entityId={placementId}");
        Assert.Equal(HttpStatusCode.OK, auditRes.StatusCode);
        var placementAudits = await auditRes.ReadJsonAsync<PagedResponse<AuditLogResponse>>();
        Assert.Contains(placementAudits.Items, x => x.Action == "CreatePlacementPendingConfirmation");
        Assert.Contains(placementAudits.Items, x => x.Action == "ConfirmPlacement");
        Assert.Contains(placementAudits.Items, x => x.Action == "AssignSupervisor");
        Assert.Contains(placementAudits.Items, x => x.Action == "StartEvaluation");
        Assert.Contains(placementAudits.Items, x => x.Action == "CompletePlacement");
    }
}
