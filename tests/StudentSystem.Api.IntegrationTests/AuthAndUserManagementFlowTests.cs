using System.Net;
using System.Net.Http.Json;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.IntegrationTests.Infrastructure;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.IntegrationTests;

/// <summary>
/// Kiểm thử đầy đủ luồng Xác thực & Quản lý người dùng (FR-01):
/// đăng nhập sai, trùng email, mật khẩu yếu, tự khóa chính mình, đăng xuất thu hồi token,
/// mở khóa tài khoản đăng nhập lại, lọc và phân trang danh sách người dùng.
/// </summary>
public sealed class AuthAndUserManagementFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AuthAndUserManagementFlowTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("student1@university.edu.vn", "WrongPassword!")]
    [InlineData("not.exist@university.edu.vn", "Student@123")]
    public async Task Login_WithInvalidCredentials_Returns401WithStandardError(string email, string password)
    {
        using var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        var err = await res.ReadJsonAsync<ApiErrorResponse>();
        Assert.Equal("invalid_credentials", err.Code);
        Assert.False(string.IsNullOrWhiteSpace(err.TraceId));
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken_SoSubsequentRefreshFailsWith401()
    {
        using var client = _factory.CreateClient();
        var auth = await client.LoginAsAsync("student1@university.edu.vn", "Student@123");

        var logoutRes = await client.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        var refreshRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refreshRes.StatusCode);
    }

    [Fact]
    public async Task AdminUserManagement_CreateDuplicate_WeakPassword_DisableSelf_LockUnlockAndFilter()
    {
        using var adminClient = _factory.CreateClient();
        var adminAuth = await adminClient.LoginAsAsync("admin@university.edu.vn", "Admin@123");

        // 1. Tạo tài khoản trùng email -> 409 Conflict
        var dupRes = await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest("student1@university.edu.vn", "Duplicate", "Pass@123", UserRole.Student));
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // 2. Tạo tài khoản mật khẩu quá ngắn (< 6 ký tự) -> 400 Bad Request
        var weakRes = await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest($"weak.{Guid.NewGuid():N}@uni.edu.vn", "Weak User", "123", UserRole.Student));
        Assert.Equal(HttpStatusCode.BadRequest, weakRes.StatusCode);

        // 3. Admin không thể tự khóa chính mình -> 400 Bad Request
        var selfLockRes = await adminClient.PatchAsJsonAsync($"/api/v1/users/{adminAuth.User.Id}/status",
            new UpdateUserStatusRequest(false, "Self lock"));
        Assert.Equal(HttpStatusCode.BadRequest, selfLockRes.StatusCode);

        // 4. Tạo user mới -> khóa -> kiểm tra bị chặn -> mở khóa -> đăng nhập lại thành công
        var email = $"unlock.{Guid.NewGuid():N}@university.edu.vn";
        var created = await (await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserRequest(email, "Unlock Test User", "Pass@123", UserRole.Student)))
            .ReadJsonAsync<UserResponse>();

        await adminClient.PatchAsJsonAsync($"/api/v1/users/{created.Id}/status", new UpdateUserStatusRequest(false, "Tạm khóa"));
        using var userClient = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden,
            (await userClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Pass@123"))).StatusCode);

        await adminClient.PatchAsJsonAsync($"/api/v1/users/{created.Id}/status", new UpdateUserStatusRequest(true, "Mở khóa lại"));
        var reloginRes = await userClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Pass@123"));
        Assert.Equal(HttpStatusCode.OK, reloginRes.StatusCode);

        // 5. Lọc danh sách theo role & phân trang
        var listRes = await adminClient.GetAsync("/api/v1/users?role=Student&isActive=true&page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var paged = await listRes.ReadJsonAsync<PagedResponse<UserResponse>>();
        Assert.True(paged.TotalCount >= 2);
        Assert.True(paged.Items.Count <= 2);
        Assert.All(paged.Items, u => Assert.Equal(UserRole.Student, u.Role));
    }
}
