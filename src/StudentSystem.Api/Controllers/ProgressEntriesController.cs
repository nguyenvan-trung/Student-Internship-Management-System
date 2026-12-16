using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Progress;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/placements/{placementId:guid}/progress-entries")]
[Tags("7. Progress Entries (Nhật ký tiến độ — Student ghi, Coordinator phản hồi)")]
public sealed class ProgressEntriesController : ControllerBase
{
    private readonly IProgressEntryService _service;

    public ProgressEntriesController(IProgressEntryService service) => _service = service;

    /// <summary>[Vai trò: Student (chính chủ) | Coordinator | Supervisor được phân công] Danh sách nhật ký tiến độ.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(IReadOnlyList<ProgressEntryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProgressEntryResponse>>> GetByPlacement(Guid placementId, CancellationToken ct)
    {
        var result = await _service.GetByPlacementAsync(placementId, ct);
        return Ok(result.Select(x => x.ToResponse()).ToList());
    }

    /// <summary>[Vai trò: Student] Tạo mục nhật ký tiến độ tuần mới (hỗ trợ WeekNumber, DueDateUtc, tự tính IsLate).</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ProgressEntryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProgressEntryResponse>> Create(Guid placementId, [FromBody] CreateProgressEntryRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(
            placementId,
            new CreateProgressEntryCommand(request.EntryDate, request.WorkSummary, request.HoursSpent, request.WeekNumber, request.DueDateUtc),
            ct);
        return CreatedAtAction(nameof(GetByPlacement), new { placementId }, result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Chỉnh sửa mục nhật ký tiến độ (chỉ khi InProgress và chưa có phản hồi).</summary>
    [HttpPut("{entryId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ProgressEntryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProgressEntryResponse>> Update(
        Guid placementId, Guid entryId, [FromBody] UpdateProgressEntryRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(
            placementId,
            entryId,
            new UpdateProgressEntryCommand(request.EntryDate, request.WorkSummary, request.HoursSpent, request.WeekNumber, request.DueDateUtc),
            ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator | CompanySupervisor | LecturerSupervisor được phân công] Ghi nhận xét phản hồi cho nhật ký.</summary>
    [HttpPost("{entryId:guid}/feedback")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrSupervisor)]
    [ProducesResponseType(typeof(ProgressEntryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProgressEntryResponse>> AddFeedback(
        Guid placementId, Guid entryId, [FromBody] AddProgressFeedbackRequest request, CancellationToken ct)
    {
        var result = await _service.AddFeedbackAsync(placementId, entryId, new AddProgressFeedbackCommand(request.Feedback), ct);
        return Ok(result.ToResponse());
    }
}
