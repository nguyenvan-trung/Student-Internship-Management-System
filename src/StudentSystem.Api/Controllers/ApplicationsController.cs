using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Domain.Applications;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/applications")]
[Tags("5. Applications (Hồ sơ ứng tuyển — Student nộp/rút, Coordinator xét duyệt)")]
public sealed class ApplicationsController : ControllerBase
{
    private readonly IApplicationService _service;
    private readonly IValidator<CreateApplicationCommand> _createValidator;
    private readonly IValidator<ReviewApplicationCommand> _reviewValidator;

    public ApplicationsController(
        IApplicationService service,
        IValidator<CreateApplicationCommand> createValidator,
        IValidator<ReviewApplicationCommand> reviewValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _reviewValidator = reviewValidator;
    }

    /// <summary>[Vai trò: Student (xem của mình) | InternshipCoordinator (xem tất cả)] Danh sách hồ sơ ứng tuyển.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireStudentOrCoordinator)]
    [ProducesResponseType(typeof(PagedResponse<ApplicationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ApplicationResponse>>> GetList(
        [FromQuery] Guid? periodId = null,
        [FromQuery] Guid? opportunityId = null,
        [FromQuery] ApplicationStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _service.GetListAsync(periodId, opportunityId, status, page, pageSize, ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }

    /// <summary>[Vai trò: Student (chính chủ) | InternshipCoordinator] Xem chi tiết hồ sơ ứng tuyển.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudentOrCoordinator)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Bước 1 — Tạo hồ sơ ứng tuyển ở trạng thái nháp (Draft).</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApplicationResponse>> CreateDraft([FromBody] CreateApplicationRequest request, CancellationToken ct)
    {
        var command = new CreateApplicationCommand(request.OpportunityId, request.CoverLetter);
        await _createValidator.ValidateAndThrowAsync(command, ct);

        var result = await _service.CreateDraftAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Chỉnh sửa thư giới thiệu của hồ sơ nháp (Draft).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> UpdateDraft(Guid id, [FromBody] UpdateApplicationRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateDraftAsync(id, new UpdateApplicationCommand(request.CoverLetter), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Bước 2 — Nộp chính thức hồ sơ ứng tuyển (Draft -> Submitted).</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> Submit(Guid id, CancellationToken ct)
    {
        var result = await _service.SubmitAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: Student] Rút hồ sơ ứng tuyển (Draft/Submitted/UnderReview -> Withdrawn).</summary>
    [HttpPost("{id:guid}/withdraw")]
    [Authorize(Policy = AuthorizationPolicies.RequireStudent)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> Withdraw(Guid id, [FromBody] WithdrawApplicationRequest? request, CancellationToken ct)
    {
        var result = await _service.WithdrawAsync(id, new WithdrawApplicationCommand(request?.Reason), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Chuyển hồ sơ sang trạng thái đang xét duyệt (Submitted -> UnderReview).</summary>
    [HttpPost("{id:guid}/start-review")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> StartReview(Guid id, CancellationToken ct)
    {
        var result = await _service.StartReviewAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Quyết định duyệt (Accept -> tự tạo Placement) hoặc từ chối (Reject -> bắt buộc lý do).</summary>
    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationResponse>> Review(Guid id, [FromBody] ReviewApplicationRequest request, CancellationToken ct)
    {
        var command = new ReviewApplicationCommand(request.Decision, request.Reason);
        await _reviewValidator.ValidateAndThrowAsync(command, ct);

        var result = await _service.ReviewAsync(id, command, ct);
        return Ok(result.ToResponse());
    }
}
