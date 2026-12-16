using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Attendance;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/placements/{placementId:guid}/attendance")]
[Tags("12. Attendance (Điểm danh thực tập theo ngày — S25)")]
public sealed class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _service;

    public AttendanceController(IAttendanceService service) => _service = service;

    /// <summary>[Vai trò: Student (chính chủ) | Coordinator | Supervisor được phân công] Tra cứu điểm danh và tổng hợp có mặt/vắng.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(AttendanceSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceSummaryResponse>> GetByPlacement(Guid placementId, CancellationToken ct)
    {
        var result = await _service.GetByPlacementAsync(placementId, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Coordinator | CompanySupervisor | LecturerSupervisor được phân công] Ghi hoặc cập nhật điểm danh theo ngày.</summary>
    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrSupervisor)]
    [ProducesResponseType(typeof(AttendanceRecordResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceRecordResponse>> Upsert(Guid placementId, [FromBody] UpsertAttendanceRequest request, CancellationToken ct)
    {
        var result = await _service.UpsertAsync(placementId, new UpsertAttendanceCommand(request.Date, request.Status, request.Note), ct);
        return Ok(result.ToResponse());
    }
}
