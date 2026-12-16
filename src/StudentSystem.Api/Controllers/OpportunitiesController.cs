using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Opportunities;
using StudentSystem.Domain.Opportunities;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/opportunities")]
[Tags("4. Opportunities (Vị trí thực tập — Coordinator quản lý, Student tra cứu)")]
public sealed class OpportunitiesController : ControllerBase
{
    private readonly IOpportunityService _service;
    private readonly IValidator<CreateOpportunityCommand> _createValidator;

    public OpportunitiesController(IOpportunityService service, IValidator<CreateOpportunityCommand> createValidator)
    {
        _service = service;
        _createValidator = createValidator;
    }

    /// <summary>[Authenticated] Tìm kiếm, lọc và phân trang vị trí thực tập (Sinh viên chỉ thấy vị trí Published hoặc đã nộp).</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(PagedResponse<OpportunityResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<OpportunityResponse>>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] Guid? periodId = null,
        [FromQuery] string? location = null,
        [FromQuery] string? field = null,
        [FromQuery] InternshipOpportunityStatus? status = null,
        [FromQuery] bool onlyAvailable = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new SearchOpportunitiesCommand(keyword, periodId, location, field, status, onlyAvailable, page, pageSize);
        var result = await _service.SearchAsync(query, ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }

    /// <summary>[Authenticated] Xem chi tiết vị trí thực tập.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(OpportunityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OpportunityResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Tạo vị trí thực tập mới ở trạng thái Draft.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(OpportunityResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<OpportunityResponse>> Create([FromBody] CreateOpportunityRequest request, CancellationToken ct)
    {
        var command = new CreateOpportunityCommand(
            request.PeriodId, request.Title, request.Organization, request.Location,
            request.Field, request.Description, request.Requirements, request.Quota, request.CompanyId);
        await _createValidator.ValidateAndThrowAsync(command, ct);

        var result = await _service.CreateAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Cập nhật thông tin và chỉ tiêu vị trí thực tập.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(OpportunityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OpportunityResponse>> Update(Guid id, [FromBody] UpdateOpportunityRequest request, CancellationToken ct)
    {
        var command = new UpdateOpportunityCommand(
            request.Title, request.Organization, request.Location,
            request.Field, request.Description, request.Requirements, request.Quota, request.CompanyId);
        var result = await _service.UpdateAsync(id, command, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Công bố hoặc mở lại vị trí thực tập (Draft/Closed -> Published).</summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(OpportunityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OpportunityResponse>> Publish(Guid id, CancellationToken ct)
    {
        var result = await _service.PublishAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Đóng nhận hồ sơ cho vị trí thực tập (Published -> Closed).</summary>
    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(OpportunityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OpportunityResponse>> Close(Guid id, CancellationToken ct)
    {
        var result = await _service.CloseAsync(id, ct);
        return Ok(result.ToResponse());
    }
}
