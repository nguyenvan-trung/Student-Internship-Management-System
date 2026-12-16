using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Users;
using StudentSystem.Domain.Users;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Tags("2. Users (Quản lý tài khoản — SystemAdministrator & Me)")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IValidator<CreateUserCommand> _createValidator;

    public UsersController(IUserService userService, IValidator<CreateUserCommand> createValidator)
    {
        _userService = userService;
        _createValidator = createValidator;
    }

    /// <summary>[Authenticated] Xem thông tin cá nhân và vai trò của tài khoản đang đăng nhập.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken ct)
    {
        var result = await _userService.GetMeAsync(ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: SystemAdministrator] Lấy danh sách tài khoản người dùng (phân trang, lọc theo vai trò/trạng thái).</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [ProducesResponseType(typeof(PagedResponse<UserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<UserResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] UserRole? role = null,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default)
    {
        var result = await _userService.GetAllAsync(page, pageSize, role, isActive, ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }

    /// <summary>[Vai trò: SystemAdministrator] Tạo tài khoản người dùng mới.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<UserResponse>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var command = new CreateUserCommand(
            request.Email, request.FullName, request.Password, request.Role,
            request.StudentCode, request.TrainingProgramId, request.CompanyId);
        await _createValidator.ValidateAndThrowAsync(command, ct);

        var result = await _userService.CreateUserAsync(command, ct);
        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: SystemAdministrator] Khóa hoặc mở khóa tài khoản (khóa sẽ thu hồi toàn bộ Refresh Token và ghi AuditLog).</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> UpdateStatus(Guid id, [FromBody] UpdateUserStatusRequest request, CancellationToken ct)
    {
        var result = await _userService.UpdateStatusAsync(id, new UpdateUserStatusCommand(request.IsActive, request.Reason), ct);
        return Ok(result.ToResponse());
    }
}
