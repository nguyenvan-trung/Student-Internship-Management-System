using System.Net;
using System.Text.Json;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.IntegrationTests.Infrastructure;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử hợp đồng API (OpenAPI/Swagger), HealthCheck và chuẩn hóa lỗi 404 NotFound.
/// </summary>
public sealed class HealthAndOpenApiContractTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public HealthAndOpenApiContractTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        using var client = _factory.CreateClient();
        var res = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task SwaggerOpenApiJson_ExposesAllModulesAndBearerSecurityScheme()
    {
        using var client = _factory.CreateClient();
        var res = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/auth/login", out _));
        Assert.True(paths.TryGetProperty("/api/v1/users", out _));
        Assert.True(paths.TryGetProperty("/api/v1/internship-periods", out _));
        Assert.True(paths.TryGetProperty("/api/v1/opportunities", out _));
        Assert.True(paths.TryGetProperty("/api/v1/applications", out _));
        Assert.True(paths.TryGetProperty("/api/v1/placements", out _));
        Assert.True(paths.TryGetProperty("/api/v1/audit-logs", out _));

        var schemes = doc.RootElement.GetProperty("components").GetProperty("securitySchemes");
        Assert.True(schemes.TryGetProperty("Bearer", out _));
    }

    [Theory]
    [InlineData("/api/v1/internship-periods/00000000-0000-0000-0000-000000000099")]
    [InlineData("/api/v1/opportunities/00000000-0000-0000-0000-000000000099")]
    [InlineData("/api/v1/applications/00000000-0000-0000-0000-000000000099")]
    [InlineData("/api/v1/placements/00000000-0000-0000-0000-000000000099")]
    public async Task NonExistentResource_Returns404WithApiErrorResponse(string url)
    {
        using var client = _factory.CreateClient();
        await client.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");

        var res = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);

        var err = await res.ReadJsonAsync<ApiErrorResponse>();
        Assert.False(string.IsNullOrWhiteSpace(err.Code));
        Assert.False(string.IsNullOrWhiteSpace(err.Message));
        Assert.False(string.IsNullOrWhiteSpace(err.TraceId));
    }
}
