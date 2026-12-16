using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Placements;
using StudentSystem.Domain.Placements;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/placements")]
[Tags("6. Placements (Đợt thực tập — Student xác nhận, Coordinator quản lý vòng đời)")]
public sealed class PlacementsController : ControllerBase
{
    private readonly IPlacementService _service;

    public PlacementsController(IPlacementService service) => _service = service;

    /// <summary>[Vai trò: Student | InternshipCoordinator | CompanySupervisor | LecturerSupervisor] Danh sách đợt thực tập theo phạm vi phân công.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(PagedResponse<PlacementResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PlacementResponse>>> GetList(
        [FromQuery] Guid? periodId = null,
        [FromQuery] PlacementStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _service.GetListAsync(periodId, status, page, pageSize, ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }

    /// <summary>[Vai trò: Student (chính chủ) | InternshipCoordinator | Supervisor được phân công] Xem chi tiết đợt thực tập.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Xác nhận nơi thực tập (PendingConfirmation -> InProgress, tự rút hồ sơ khác &amp; hủy offer khác cùng kỳ).</summary>
    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> Confirm(Guid id, CancellationToken ct)
    {
        var result = await _service.ConfirmAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student (khi PendingConfirmation) | InternshipCoordinator] Hủy đợt thực tập (bắt buộc lý do; hoàn chỉ tiêu nếu hủy từ PendingConfirmation).</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudentOrCoordinator)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> Cancel(Guid id, [FromBody] CancelPlacementRequest request, CancellationToken ct)
    {
        var result = await _service.CancelAsync(id, new CancelPlacementCommand(request.Reason), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Phân công người hướng dẫn doanh nghiệp và/hoặc giảng viên hướng dẫn (S17-S19).</summary>
    [HttpPut("{id:guid}/supervisor")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> AssignSupervisor(Guid id, [FromBody] AssignSupervisorRequest request, CancellationToken ct)
    {
        var result = await _service.AssignSupervisorAsync(
            id,
            new AssignSupervisorCommand(
                request.SupervisorName,
                request.SupervisorContact,
                request.SupervisorId,
                request.LecturerSupervisorId,
                request.LecturerSupervisorName,
                request.LecturerSupervisorContact),
            ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Chuyển đợt thực tập sang giai đoạn chờ đánh giá (InProgress -> AwaitingEvaluation).</summary>
    [HttpPost("{id:guid}/start-evaluation")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> StartEvaluation(Guid id, CancellationToken ct)
    {
        var result = await _service.StartEvaluationAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Chốt hoàn tất kết quả thực tập (AwaitingEvaluation -> Completed, yêu cầu đã có Evaluation).</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PlacementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementResponse>> Complete(Guid id, CancellationToken ct)
    {
        var result = await _service.CompleteAsync(id, ct);
        return Ok(result.ToResponse());
    }
}
