using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Domain.Opportunities;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử luồng quản lý Kỳ thực tập và Vị trí thực tập (FR-02, FR-03):
/// validation khoảng ngày sai, đóng kỳ tự đóng vị trí Published, mở lại vị trí Closed,
/// và tìm kiếm / lọc / phân trang vị trí thực tập.
/// </summary>
public sealed class OpportunitySearchAndPeriodLifecycleFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public OpportunitySearchAndPeriodLifecycleFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreatePeriod_WithInvalidDates_Returns400WithValidationErrors()
    {
        using var coordClient = _factory.CreateClient();
        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");

        var now = _factory.Clock.UtcNow;
        var res = await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ lỗi ngày", now.AddDays(30), now.AddDays(10), now.AddDays(50), 0));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var err = await res.ReadJsonAsync<ApiErrorResponse>();
        Assert.Equal("validation_failed", err.Code);
        Assert.NotNull(err.Errors);
        Assert.NotEmpty(err.Errors!);
    }

    [Fact]
    public async Task ClosingPeriod_AutoClosesPublishedOpportunities_AndBlocksNewApplications()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ AutoClose Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "Cloud Intern", "CMC", "Đà Nẵng", "Cloud", "Desc", "Req", 3)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // Đóng kỳ -> vị trí Published phải tự chuyển sang Closed
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/close", null);

        var oppAfterClose = await (await coordClient.GetAsync($"/api/v1/opportunities/{opp.Id}"))
            .ReadJsonAsync<OpportunityResponse>();
        Assert.Equal(InternshipOpportunityStatus.Closed, oppAfterClose.Status);

        // Sinh viên không thể tạo hồ sơ mới vào kỳ đã đóng -> 409 Conflict
        var applyRes = await studentClient.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Nộp sau khi kỳ đóng"));
        Assert.Equal(HttpStatusCode.Conflict, applyRes.StatusCode);
    }

    [Fact]
    public async Task OpportunitySearch_FiltersByKeywordLocationFieldAndOnlyAvailable_AndSupportsReopen()
    {
        using var coordClient = _factory.CreateClient();
        using var studentClient = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await studentClient.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ Search Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var oppA = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "UniqueAIResearcher", "VinAI", "Đà Nẵng", "ArtificialIntelligence", "Deep learning", "Python", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{oppA.Id}/publish", null);

        // Đóng rồi mở lại vị trí khi kỳ còn Open & chưa quá hạn
        await coordClient.PostAsync($"/api/v1/opportunities/{oppA.Id}/close", null);
        var reopenRes = await coordClient.PostAsync($"/api/v1/opportunities/{oppA.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, reopenRes.StatusCode);

        // Tìm kiếm kết hợp keyword + location + field + onlyAvailable
        var searchRes = await studentClient.GetAsync(
            $"/api/v1/opportunities?periodId={period.Id}&keyword=UniqueAI&location=Đà Nẵng&field=ArtificialIntelligence&onlyAvailable=true&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var paged = await searchRes.ReadJsonAsync<PagedResponse<OpportunityResponse>>();
        Assert.Single(paged.Items);
        Assert.Equal(oppA.Id, paged.Items[0].Id);
    }
}
