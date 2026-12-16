using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.FinalReports;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/placements/{placementId:guid}/final-report")]
[Tags("13. Final Reports (Báo cáo cuối kỳ, hạn nộp & điều kiện chấm điểm — S26, S27)")]
public sealed class FinalReportsController : ControllerBase
{
    private readonly IFinalReportService _service;

    public FinalReportsController(IFinalReportService service) => _service = service;

    /// <summary>[Vai trò: Student (chính chủ) | Coordinator | Supervisor được phân công] Xem báo cáo cuối kỳ của đợt thực tập.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(FinalReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FinalReportResponse>> Get(Guid placementId, CancellationToken ct)
    {
        var result = await _service.GetByPlacementAsync(placementId, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Nộp hoặc nộp lại báo cáo cuối kỳ (áp dụng hạn nộp FinalReportDeadlineUtc nếu có).</summary>
    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(FinalReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FinalReportResponse>> Submit(Guid placementId, [FromBody] SubmitFinalReportRequest request, CancellationToken ct)
    {
        var result = await _service.SubmitAsync(placementId, new SubmitFinalReportCommand(request.Title, request.Content, request.AttachmentUrl), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Coordinator | CompanySupervisor | LecturerSupervisor được phân công] Phê duyệt (Approved) hoặc yêu cầu sửa (RevisionRequested).</summary>
    [HttpPost("review")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrSupervisor)]
    [ProducesResponseType(typeof(FinalReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FinalReportResponse>> Review(Guid placementId, [FromBody] ReviewFinalReportRequest request, CancellationToken ct)
    {
        var result = await _service.ReviewAsync(placementId, new ReviewFinalReportCommand(request.Decision, request.Feedback), ct);
        return Ok(result.ToResponse());
    }
}
