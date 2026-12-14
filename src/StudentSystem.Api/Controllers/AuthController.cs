using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Auth;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Tags("1. Auth (Xác thực & Phiên làm việc)")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    /// <summary>[Public] Đăng nhập bằng email và mật khẩu để nhận JWT Access Token và Refresh Token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthTokenResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(new LoginCommand(request.Email, request.Password), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Public] Làm mới phiên làm việc (Refresh Token Rotation).</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthTokenResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await _authService.RefreshAsync(new RefreshTokenCommand(request.RefreshToken), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Authenticated] Đăng xuất và thu hồi Refresh Token.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        await _authService.LogoutAsync(new LogoutCommand(request.RefreshToken), ct);
        return NoContent();
    }
}
