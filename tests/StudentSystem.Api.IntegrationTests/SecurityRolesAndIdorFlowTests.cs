using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử toàn bộ luồng bảo mật, phân quyền giữa 3 vai trò (Student / Coordinator / Admin),
/// chống IDOR giữa các sinh viên, Refresh Token Rotation và khóa tài khoản thu hồi phiên.
/// </summary>
public sealed class SecurityRolesAndIdorFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public SecurityRolesAndIdorFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RoleSeparation_Enforces401And403AcrossAllRoles()
    {
        using var client = _factory.CreateClient();

        // 1. Chưa đăng nhập -> 401 Unauthorized
        var unauthRes = await client.GetAsync("/api/v1/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // 2. Student KHÔNG được gọi endpoint của Admin hoặc Coordinator -> 403 Forbidden
        await client.LoginAsAsync("student1@university.edu.vn", "Student@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Hack", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(10), DateTimeOffset.UtcNow.AddDays(5), 1))).StatusCode);

        // 3. SystemAdministrator KHÔNG được gọi endpoint nghiệp vụ của Student hoặc Coordinator -> 403 Forbidden
        await client.LoginAsAsync("admin@university.edu.vn", "Admin@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(Guid.NewGuid(), "Admin apply"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Admin period", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(10), DateTimeOffset.UtcNow.AddDays(5), 1))).StatusCode);

        // 4. InternshipCoordinator KHÔNG được quản lý tài khoản người dùng của Admin -> 403 Forbidden
        await client.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/users")).StatusCode);
    }

    [Fact]
    public async Task CrossStudentIdor_IsBlockedOnApplicationAndPlacement()
    {
        using var coordClient = _factory.CreateClient();
        using var student1Client = _factory.CreateClient();
        using var student2Client = _factory.CreateClient();

        await coordClient.LoginAsAsync("coordinator@university.edu.vn", "Coord@123");
        await student1Client.LoginAsAsync("student1@university.edu.vn", "Student@123");
        await student2Client.LoginAsAsync("student2@university.edu.vn", "Student@123");

        var now = _factory.Clock.UtcNow;
        var period = await (await coordClient.PostAsJsonAsync("/api/v1/internship-periods",
            new CreatePeriodRequest("Kỳ IDOR Test", now.AddDays(-1), now.AddDays(60), now.AddDays(20), 3)))
            .ReadJsonAsync<PeriodResponse>();
        await coordClient.PostAsync($"/api/v1/internship-periods/{period.Id}/open", null);

        var opp = await (await coordClient.PostAsJsonAsync("/api/v1/opportunities",
            new CreateOpportunityRequest(period.Id, "IDOR Position", "FPT", "HN", "IT", "Desc", "Req", 2)))
            .ReadJsonAsync<OpportunityResponse>();
        await coordClient.PostAsync($"/api/v1/opportunities/{opp.Id}/publish", null);

        // Sinh viên 1 tạo hồ sơ nháp
        var app1 = await (await student1Client.PostAsJsonAsync("/api/v1/applications",
            new CreateApplicationRequest(opp.Id, "Hồ sơ của SV 1")))
            .ReadJsonAsync<ApplicationResponse>();

        // Sinh viên 2 cố gắng xem / sửa / nộp / rút hồ sơ của Sinh viên 1 -> tất cả phải trả 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.GetAsync($"/api/v1/applications/{app1.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.PutAsJsonAsync($"/api/v1/applications/{app1.Id}", new UpdateApplicationRequest("Hack"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.PostAsync($"/api/v1/applications/{app1.Id}/submit", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/withdraw", new WithdrawApplicationRequest("Hack"))).StatusCode);

        // Sinh viên 1 nộp -> Coordinator duyệt -> tạo Placement của SV 1
        await student1Client.PostAsync($"/api/v1/applications/{app1.Id}/submit", null);
        var accepted = await (await coordClient.PostAsJsonAsync($"/api/v1/applications/{app1.Id}/review",
            new ReviewApplicationRequest(ReviewDecision.Accept, null))).ReadJsonAsync<ApplicationResponse>();
        var placement1Id = accepted.CreatedPlacementId!.Value;

        // Sinh viên 2 cố gắng xem / xác nhận / hủy Placement của Sinh viên 1 -> 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.GetAsync($"/api/v1/placements/{placement1Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.PostAsync($"/api/v1/placements/{placement1Id}/confirm", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student2Client.PostAsJsonAsync($"/api/v1/placements/{placement1Id}/cancel", new CancelPlacementRequest("Hack"))).StatusCode);
    }

    [Fact]
    public async Task RefreshTokenRotation_AndAdminAccountLock_RevokesSessionImmediately()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();

        await adminClient.LoginAsAsync("admin@university.edu.vn", "Admin@123");

        // Tạo tài khoản riêng để test khóa không ảnh hưởng các test khác
        var email = $"locktest.{Guid.NewGuid():N}@university.edu.vn";
        var createdUser = await (await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest(email, "User Lock Test", "Pass@123", UserRole.Student)))
            .ReadJsonAsync<UserResponse>();

        // 1. Đăng nhập -> lấy cặp token ban đầu
        var auth1 = await userClient.LoginAsAsync(email, "Pass@123");

        // 2. Refresh -> lấy cặp token mới (token cũ bị revoke do rotation)
        var refreshRes = await userClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        var auth2 = await refreshRes.ReadJsonAsync<AuthTokenResponse>();
        Assert.NotEqual(auth1.RefreshToken, auth2.RefreshToken);

        // 3. Dùng lại Refresh Token cũ -> 401 Unauthorized
        var replayRes = await userClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, replayRes.StatusCode);

        // 4. Admin khóa tài khoản -> thu hồi toàn bộ refresh token hiện hành
        var lockRes = await adminClient.PatchAsJsonAsync($"/api/v1/users/{createdUser.Id}/status",
            new UpdateUserStatusRequest(false, "Vi phạm quy chế thực tập"));
        Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);

        // 5. Refresh bằng token mới nhất (auth2) -> bị chặn 401 Unauthorized
        var refreshAfterLock = await userClient.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth2.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLock.StatusCode);

        // 6. Đăng nhập lại bằng tài khoản đã khóa -> 403 Forbidden
        var loginAfterLock = await userClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Pass@123"));
        Assert.Equal(HttpStatusCode.Forbidden, loginAfterLock.StatusCode);
    }
}
