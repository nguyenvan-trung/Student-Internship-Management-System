using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Evaluations;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/placements/{placementId:guid}/evaluation")]
[Tags("8. Evaluations (Phiếu đánh giá cuối kỳ — Coordinator chấm, Student xem sau khi Completed)")]
public sealed class EvaluationsController : ControllerBase
{
    private readonly IEvaluationService _service;
    private readonly IValidator<UpsertEvaluationCommand> _validator;

    public EvaluationsController(IEvaluationService service, IValidator<UpsertEvaluationCommand> validator)
    {
        _service = service;
        _validator = validator;
    }

    /// <summary>[Vai trò: Student (sau Completed) | Coordinator | Supervisor được phân công] Xem phiếu đánh giá.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequirePlacementParticipant)]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EvaluationResponse>> Get(Guid placementId, CancellationToken ct)
    {
        var result = await _service.GetByPlacementAsync(placementId, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Coordinator | CompanySupervisor | LecturerSupervisor được phân công] Lập/cập nhật phiếu đánh giá (Server tự tính TotalScore &amp; Outcome).</summary>
    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrSupervisor)]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EvaluationResponse>> Upsert(Guid placementId, [FromBody] UpsertEvaluationRequest request, CancellationToken ct)
    {
        var command = new UpsertEvaluationCommand(
            request.AttitudeScore, request.TechnicalScore, request.ReportingScore, request.Comments);
        await _validator.ValidateAndThrowAsync(command, ct);

        var result = await _service.UpsertAsync(placementId, command, ct);
        return Ok(result.ToResponse());
    }
}
