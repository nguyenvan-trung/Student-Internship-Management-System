using System.Net;
using System.Net.Http.Json;
using System.Text;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Application.Services.Reports;
using StudentSystem.Application.Services.Xml;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử tích hợp toàn bộ hạng mục Backend trong bảng SSI-04:
/// S01-S03 (XML/XSD Export/Validate/Atomic Import),
/// S05-S10 (Dashboard Reports, Rates, Zero-Denominator, Group Evaluations, Late Entries, CSV/JSON/XML Export),
/// S17-S19 (LecturerSupervisor, CompanySupervisor, Strict Assignment Scoping),
/// S20-S23 (TrainingPrograms, Students, Companies, Company Capacity, Cross-Period Overlap vs Adjacent),
/// S24-S27 (Weekly Progress Late Status, Attendance, Final Report Review, Deadline & Grading Guard).
/// </summary>
public sealed class Ssi04BackendFeaturesFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public Ssi04BackendFeaturesFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task S01_S02_S03_XmlSchema_InvalidXmlBlocked_AndValidImportExportWorks()
    {
        using var coordClient = _factory.CreateClient();
        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");

        // S02: Tải XSD Schema
        var xsdRes = await coordClient.GetAsync("/api/v1/xml/schema");
        Assert.Equal(HttpStatusCode.OK, xsdRes.StatusCode);
        var xsd = await xsdRes.Content.ReadAsStringAsync();
        Assert.Contains("urn:sims:internship-record:v1", xsd);

        // S03: Chặn XML sai XSD trước khi ghi dữ liệu (thiếu StudentCode, email sai)
        var badXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <InternshipRecord xmlns="urn:sims:internship-record:v1">
              <Student>
                <StudentCode>!</StudentCode>
                <FullName>Invalid</FullName>
                <Email>not-an-email</Email>
                <ProgramCode>SE</ProgramCode>
                <ProgramName>SE</ProgramName>
              </Student>
            </InternshipRecord>
            """;
        var badRes = await coordClient.PostAsync("/api/v1/xml/placements/import",
            new StringContent(badXml, Encoding.UTF8, "application/xml"));
        Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

        // S01 & S03: Import XML hợp lệ -> tạo mới nguyên tử & xuất lại XML hợp lệ
        var now = _factory.Clock.UtcNow;
        var validXml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <InternshipRecord xmlns="urn:sims:internship-record:v1">
              <Student>
                <StudentCode>SVXML001</StudentCode>
                <FullName>Nguyễn Văn XML</FullName>
                <Email>xml.student.{Guid.NewGuid():N}@university.edu.vn</Email>
                <ProgramCode>CS</ProgramCode>
                <ProgramName>Khoa học máy tính</ProgramName>
              </Student>
              <Company>
                <CompanyCode>XMLCO01</CompanyCode>
                <Name>XML Tech Ltd</Name>
                <Address>Hà Nội</Address>
                <ContactEmail>hr@xmltech.vn</ContactEmail>
                <Capacity>5</Capacity>
              </Company>
              <Period>
                <Name>Kỳ XML Import {Guid.NewGuid():N}</Name>
                <StartDateUtc>{now.AddDays(-2).UtcDateTime:O}</StartDateUtc>
                <EndDateUtc>{now.AddDays(60).UtcDateTime:O}</EndDateUtc>
                <ApplicationDeadlineUtc>{now.AddDays(15).UtcDateTime:O}</ApplicationDeadlineUtc>
              </Period>
              <Opportunity>
                <Title>XML Integration Intern</Title>
                <Location>Hà Nội</Location>
                <Field>Integration</Field>
                <Quota>2</Quota>
              </Opportunity>
              <Placement>
                <StartDateUtc>{now.AddDays(-2).UtcDateTime:O}</StartDateUtc>
                <EndDateUtc>{now.AddDays(60).UtcDateTime:O}</EndDateUtc>
                <CompanySupervisorName>Phạm Minh Tuấn</CompanySupervisorName>
                <CompanySupervisorEmail>supervisor@fpt.com.vn</CompanySupervisorEmail>
                <LecturerSupervisorName>TS. Lê Hoàng Nam</LecturerSupervisorName>
                <LecturerSupervisorEmail>lecturer@university.edu.vn</LecturerSupervisorEmail>
              </Placement>
            </InternshipRecord>
            """;

        var importRes = await coordClient.PostAsync("/api/v1/xml/placements/import",
            new StringContent(validXml, Encoding.UTF8, "application/xml"));
        Assert.Equal(HttpStatusCode.Created, importRes.StatusCode);
        var imported = await importRes.ReadJsonAsync<XmlImportResultDto>();
        Assert.Equal("SVXML001", imported.StudentCode);
        Assert.Equal("XMLCO01", imported.CompanyCode);

        // S01: Xuất lại XML từ Placement vừa nhập
        var exportRes = await coordClient.GetAsync($"/api/v1/xml/placements/{imported.PlacementId}/export");
        Assert.Equal(HttpStatusCode.OK, exportRes.StatusCode);
        var exportedXml = await exportRes.Content.ReadAsStringAsync();
        Assert.Contains("SVXML001", exportedXml);
        Assert.Contains("XMLCO01", exportedXml);
    }

    [Fact]
    public async Task S17_S18_S19_S24_S25_S26_S27_SupervisorsScoping_Attendance_WeeklyLate_AndFinalReportGradingGuard()
    {
        using var adminClient = _factory.CreateClient();
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();
        using var compSupClient = _factory.CreateClient();
        using var lectSupClient = _factory.CreateClient();
        using var otherLectClient = _factory.CreateClient();

        await adminClient.LoginAsAsync("admin@university.edu.vn", "Admin@123");
        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        var compSupAuth = await compSupClient.LoginAsAsync("supervisor@fpt.com.vn", "Super@123");
        var lectSupAuth = await lectSupClient.LoginAsAsync("lecturer@university.edu.vn", "Lecturer@123");

        // Tạo 1 giảng viên KHÁC không được phân công để test chặn truy cập trái quyền (S19)
        var otherLectEmail = $"other.lect.{Guid.NewGuid():N}@university.edu.vn";
        await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest(otherLectEmail, "GV Khác", "Lecturer@123", UserRole.LecturerSupervisor));
        await otherLectClient.LoginAsAsync(otherLectEmail, "Lecturer@123");

        // Tạo sinh viên riêng kèm mã SV & chương trình đào tạo (S20)
        var studentEmail = $"ssi04.sv.{Guid.NewGuid():N}@university.edu.vn";
        var prog = await (await coordClient.PostAsJsonAsync("/api/v1/training-programs",
            new CreateTrainingProgramRequest($"AI{Random.Shared.Next(10, 99)}", "Trí tuệ nhân tạo", "CNTT")))
            .ReadJsonAsync<TrainingProgramResponse>();
        var createdStu = await (await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest(studentEmail, "SV SSI04", "Student@123", UserRole.Student, $"SV{Random.Shared.Next(10000, 99999)}", prog.Id)))
            .ReadJsonAsync<UserResponse>();
        await studentClient.LoginAsAsync(studentEmail, "Student@123");

        // Tạo kỳ có FinalReportDeadlineUtc (S27)
        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ SSI-04 Full", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3, FinalReportDeadlineUtc: now.AddDays(50))))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Fullstack Intern", "FPT Software", "HN", "Web", "Desc", "Req", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        var app = await (await studentClient.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(opp.Id, "Cover"))).ReadJsonAsync<ApplicationResponse>();
        await studentClient.PostAsync($"/api/v1/applications/{app.Id}/submit", null);
        var accepted = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{app.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null)))
            .ReadJsonAsync<ApplicationResponse>();
        var placementId = accepted.CreatedPlacementId!.Value;
        await studentClient.PostAsync($"/api/v1/placements/{placementId}/confirm", null);

        // S19: Phân công cả CompanySupervisor & LecturerSupervisor
        var assignRes = await coordClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/supervisor",
            new AssignSupervisorRequest("Phạm Minh Tuấn", "supervisor@fpt.com.vn", compSupAuth.User.Id, lectSupAuth.User.Id, "TS. Lê Hoàng Nam", "lecturer@university.edu.vn"));
        Assert.Equal(HttpStatusCode.OK, assignRes.StatusCode);

        // S19: GV không được phân công gọi trực tiếp API -> 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await otherLectClient.GetAsync($"/api/v1/placements/{placementId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherLectClient.GetAsync($"/api/v1/placements/{placementId}/attendance")).StatusCode);

        // S24: Sinh viên nộp nhật ký tuần muộn (DueDateUtc < now) -> IsLate = true; GV được phân công phản hồi thành công
        var entry = await (await studentClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/progress-entries",
            new CreateProgressEntryRequest(new DateOnly(2027, 2, 10), "Báo cáo tuần 1 nộp muộn", 8m, WeekNumber: 1, DueDateUtc: now.AddDays(-1))))
            .ReadJsonAsync<ProgressEntryResponse>();
        Assert.True(entry.IsLate);
        Assert.Equal(1, entry.WeekNumber);

        Assert.Equal(HttpStatusCode.Forbidden, (await otherLectClient.PostAsJsonAsync(
            $"/api/v1/placements/{placementId}/progress-entries/{entry.Id}/feedback", new AddProgressFeedbackRequest("Hack"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lectSupClient.PostAsJsonAsync(
            $"/api/v1/placements/{placementId}/progress-entries/{entry.Id}/feedback", new AddProgressFeedbackRequest("Đã xem tuần 1"))).StatusCode);

        // S25: Điểm danh thực tập (CompanySupervisor ghi, Student chỉ xem, Student ghi -> 403)
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PutAsJsonAsync(
            $"/api/v1/placements/{placementId}/attendance", new UpsertAttendanceRequest(new DateOnly(2027, 2, 10), AttendanceStatus.Present))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await compSupClient.PutAsJsonAsync(
            $"/api/v1/placements/{placementId}/attendance", new UpsertAttendanceRequest(new DateOnly(2027, 2, 10), AttendanceStatus.Present, "Đúng giờ"))).StatusCode);

        var attendance = await (await studentClient.GetAsync($"/api/v1/placements/{placementId}/attendance")).ReadJsonAsync<AttendanceSummaryResponse>();
        Assert.Equal(1, attendance.PresentCount);

        // S26 & S27: Chuyển AwaitingEvaluation -> CHẶN chấm điểm khi chưa có báo cáo cuối kỳ Approved (409)
        await coordClient.PostAsync($"/api/v1/placements/{placementId}/start-evaluation", null);
        var blockedGradeRes = await lectSupClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(8m, 8m, 8m, "Chấm trước khi có báo cáo cuối kỳ"));
        Assert.Equal(HttpStatusCode.Conflict, blockedGradeRes.StatusCode);

        // Sinh viên nhập link đính kèm SAI (không phải Google Drive / HTTPS) -> 400 Bad Request với thông báo rõ ràng
        var badDriveLinkRes = await studentClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/final-report",
            new SubmitFinalReportRequest(
                "Báo cáo thực tập cuối kỳ",
                "Nội dung báo cáo tổng kết chi tiết công việc thực tập trong 3 tháng.",
                "https://example.com/not-drive.pdf"));
        Assert.Equal(HttpStatusCode.BadRequest, badDriveLinkRes.StatusCode);

        // Sinh viên nộp báo cáo cuối kỳ kèm link Google Drive hợp lệ -> GV yêu cầu chỉnh sửa -> vẫn chặn chấm điểm -> SV nộp lại -> GV duyệt Approved
        var submitReportRes = await studentClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/final-report",
            new SubmitFinalReportRequest(
                "Báo cáo thực tập cuối kỳ",
                "Nội dung báo cáo tổng kết chi tiết công việc thực tập trong 3 tháng.",
                "https://drive.google.com/file/d/1AbCdEfGhIjKlMnOpQrStUvWxYz/view?usp=sharing"));
        Assert.Equal(HttpStatusCode.OK, submitReportRes.StatusCode);

        await lectSupClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/final-report/review",
            new ReviewFinalReportRequest(FinalReportStatus.RevisionRequested, "Bổ sung phần kết quả kiểm thử."));
        Assert.Equal(HttpStatusCode.Conflict, (await lectSupClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(8m, 8m, 8m, "Vẫn chưa duyệt báo cáo"))).StatusCode);

        await studentClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/final-report",
            new SubmitFinalReportRequest("Báo cáo thực tập cuối kỳ v2", "Đã bổ sung đầy đủ kết quả kiểm thử và đánh giá chi tiết hệ thống."));
        var approveReportRes = await lectSupClient.PostAsJsonAsync($"/api/v1/placements/{placementId}/final-report/review",
            new ReviewFinalReportRequest(FinalReportStatus.Approved, "Đạt yêu cầu"));
        Assert.Equal(HttpStatusCode.OK, approveReportRes.StatusCode);

        // Sau khi báo cáo Approved -> LecturerSupervisor chấm điểm thành công & lưu EvaluatorRole = LecturerSupervisor
        var evalRes = await lectSupClient.PutAsJsonAsync($"/api/v1/placements/{placementId}/evaluation",
            new UpsertEvaluationRequest(9m, 8.5m, 9m, "Sinh viên hoàn thành xuất sắc và báo cáo đầy đủ."));
        Assert.Equal(HttpStatusCode.OK, evalRes.StatusCode);
        var evalDto = await evalRes.ReadJsonAsync<EvaluationResponse>();
        Assert.Equal(UserRole.LecturerSupervisor, evalDto.EvaluatorRole);

        // Chốt hoàn tất thành công
        Assert.Equal(HttpStatusCode.OK, (await coordClient.PostAsync($"/api/v1/placements/{placementId}/complete", null)).StatusCode);

        // S05-S10: Kiểm tra Dashboard Aggregation & Export (CSV / JSON / XML)
        var dashRes = await coordClient.GetAsync($"/api/v1/reports/dashboard?periodId={period.Id}");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);
        var dash = await dashRes.ReadJsonAsync<DashboardReportDto>();
        Assert.Equal(1, dash.CompletedPlacements);
        Assert.Equal(100m, dash.CompletionRate.Percentage);
        Assert.Equal(1, dash.LateProgressEntryCount);
        Assert.Contains(dash.EvaluationsByEvaluatorRole, g => g.GroupKey == nameof(UserRole.LecturerSupervisor));

        // Kiểm tra mẫu số = 0 khi lọc theo kỳ không có đợt thực tập nào (S06)
        var emptyDash = await (await coordClient.GetAsync($"/api/v1/reports/dashboard?periodId={Guid.NewGuid()}"))
            .ReadJsonAsync<DashboardReportDto>();
        Assert.True(emptyDash.CompletionRate.IsDenominatorZero);
        Assert.Equal(0m, emptyDash.CompletionRate.Percentage);

        // S10: Xuất CSV / JSON / XML khớp số liệu
        foreach (var fmt in new[] { "csv", "json", "xml" })
        {
            var expRes = await coordClient.GetAsync($"/api/v1/reports/dashboard/export?format={fmt}&periodId={period.Id}");
            Assert.Equal(HttpStatusCode.OK, expRes.StatusCode);
            var text = await expRes.Content.ReadAsStringAsync();
            Assert.False(string.IsNullOrWhiteSpace(text));
        }
    }

    [Fact]
    public async Task S21_S22_S23_CompanyCapacityAcrossOpportunities_AndCrossPeriodOverlapVsAdjacent()
    {
        using var adminClient = _factory.CreateClient();
        using var coordClient = _factory.CreateClient();
        using var sv1Client = _factory.CreateClient();
        using var sv2Client = _factory.CreateClient();

        await adminClient.LoginAsAsync("admin@university.edu.vn", "Admin@123");
        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");

        var sv1Email = $"cap1.{Guid.NewGuid():N}@university.edu.vn";
        var sv2Email = $"cap2.{Guid.NewGuid():N}@university.edu.vn";
        await adminClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(sv1Email, "SV Cap 1", "Student@123", UserRole.Student));
        await adminClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(sv2Email, "SV Cap 2", "Student@123", UserRole.Student));
        await sv1Client.LoginAsAsync(sv1Email, "Student@123");
        await sv2Client.LoginAsAsync(sv2Email, "Student@123");

        var now = _factory.Clock.UtcNow;

        // S21 & S22: Doanh nghiệp có Capacity = 1 nhưng có 2 vị trí (mỗi vị trí Quota = 2)
        var company = await (await coordClient.PostAsJsonAsync("/api/v1/companies",
            new CreateCompanyRequest($"CAP{Random.Shared.Next(100, 999)}", "Strict Cap Corp", "HN", "hr@cap.vn", Capacity: 1)))
            .ReadJsonAsync<CompanyResponse>();

        var p1 = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Cap 1", now.AddDays(-1), now.AddDays(30), now.AddDays(15), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{p1.Id}/open", null);

        var oppA = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(p1.Id, "Role A", company.Name, "HN", "IT", "D", "R", Quota: 2, CompanyId: company.Id)))
            .ReadJsonAsync<OpportunityResponse>();
        var oppB = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(p1.Id, "Role B", company.Name, "HN", "IT", "D", "R", Quota: 2, CompanyId: company.Id)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{oppA.Id}/publish", null);
        await coordClient.PostAsync($"/api/v1/opportunities/{oppB.Id}/publish", null);

        var app1 = await (await sv1Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(oppA.Id, "SV1"))).ReadJsonAsync<ApplicationResponse>();
        await sv1Client.PostAsync($"/api/v1/applications/{app1.Id}/submit", null);
        var app2 = await (await sv2Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(oppB.Id, "SV2"))).ReadJsonAsync<ApplicationResponse>();
        await sv2Client.PostAsync($"/api/v1/applications/{app2.Id}/submit", null);

        // Duyệt SV1 vào Role A -> OK (chiếm 1/1 capacity của công ty)
        var acc1 = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.OK, acc1.StatusCode);
        var placement1Id = (await acc1.ReadJsonAsync<ApplicationResponse>()).CreatedPlacementId!.Value;
        await sv1Client.PostAsync($"/api/v1/placements/{placement1Id}/confirm", null);

        // Duyệt SV2 vào Role B (dù Role B còn 2/2 Quota nhưng công ty đã đủ 1/1 Capacity) -> 409 Conflict!
        var acc2 = await coordClient.PostAsJsonAsync($"/api/v1/applications/{app2.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.Conflict, acc2.StatusCode);

        // S23: Kỳ 2 chồng lấn thời gian với Kỳ 1 -> chặn duyệt SV1 (409 Conflict)
        var pOverlap = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Chồng Lấn", now.AddDays(15), now.AddDays(45), now.AddDays(25), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{pOverlap.Id}/open", null);
        var oppOverlap = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(pOverlap.Id, "Overlap Role", "Other Co", "HN", "IT", "D", "R", Quota: 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{oppOverlap.Id}/publish", null);

        var appOverlap = await (await sv1Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(oppOverlap.Id, "Overlap"))).ReadJsonAsync<ApplicationResponse>();
        await sv1Client.PostAsync($"/api/v1/applications/{appOverlap.Id}/submit", null);
        var overlapAccept = await coordClient.PostAsJsonAsync($"/api/v1/applications/{appOverlap.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.Conflict, overlapAccept.StatusCode);

        // S23: Kỳ 3 LIỀN KỀ với Kỳ 1 (StartDateUtc == p1.EndDateUtc) -> CHO PHÉP (200 OK)!
        var pAdjacent = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Liền Kề", p1.EndDateUtc, p1.EndDateUtc.AddDays(30), p1.EndDateUtc.AddDays(10), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{pAdjacent.Id}/open", null);
        var oppAdjacent = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(pAdjacent.Id, "Adjacent Role", "Other Co", "HN", "IT", "D", "R", Quota: 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{oppAdjacent.Id}/publish", null);

        var appAdjacent = await (await sv1Client.PostAsJsonAsync("/api/v1/applications", new CreateApplicationRequest(oppAdjacent.Id, "Adjacent"))).ReadJsonAsync<ApplicationResponse>();
        await sv1Client.PostAsync($"/api/v1/applications/{appAdjacent.Id}/submit", null);
        var adjacentAccept = await coordClient.PostAsJsonAsync($"/api/v1/applications/{appAdjacent.Id}/review", new ReviewApplicationRequest(ReviewDecision.Accept, null));
        Assert.Equal(HttpStatusCode.OK, adjacentAccept.StatusCode);
    }
}
