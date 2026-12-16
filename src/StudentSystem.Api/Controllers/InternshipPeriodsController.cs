using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.InternshipPeriods;
using StudentSystem.Domain.InternshipPeriods;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/internship-periods")]
[Tags("3. Internship Periods (Kỳ thực tập — InternshipCoordinator)")]
public sealed class InternshipPeriodsController : ControllerBase
{
    private readonly IInternshipPeriodService _service;
    private readonly IValidator<CreatePeriodCommand> _createValidator;

    public InternshipPeriodsController(IInternshipPeriodService service, IValidator<CreatePeriodCommand> createValidator)
    {
        _service = service;
        _createValidator = createValidator;
    }

    /// <summary>[Authenticated] Lấy danh sách kỳ thực tập (lọc tùy chọn theo trạng thái).</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<PeriodResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PeriodResponse>>> GetAll([FromQuery] InternshipPeriodStatus? status = null, CancellationToken ct = default)
    {
        var result = await _service.GetAllAsync(status, ct);
        return Ok(result.Select(x => x.ToResponse()).ToList());
    }

    /// <summary>[Authenticated] Xem chi tiết một kỳ thực tập.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Tạo mới kỳ thực tập ở trạng thái Draft.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PeriodResponse>> Create([FromBody] CreatePeriodRequest request, CancellationToken ct)
    {
        var command = new CreatePeriodCommand(
            request.Name, request.StartDateUtc, request.EndDateUtc, request.ApplicationDeadlineUtc,
            request.MaxApplicationsPerStudent, request.FinalReportDeadlineUtc);
        await _createValidator.ValidateAndThrowAsync(command, ct);

        var result = await _service.CreateAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Cập nhật thông tin kỳ thực tập (chỉ khi ở trạng thái Draft).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> Update(Guid id, [FromBody] UpdatePeriodRequest request, CancellationToken ct)
    {
        var command = new UpdatePeriodCommand(
            request.Name, request.StartDateUtc, request.EndDateUtc, request.ApplicationDeadlineUtc,
            request.MaxApplicationsPerStudent, request.FinalReportDeadlineUtc);
        var result = await _service.UpdateAsync(id, command, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Mở kỳ thực tập (Draft -> Open).</summary>
    [HttpPost("{id:guid}/open")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> Open(Guid id, CancellationToken ct)
    {
        var result = await _service.OpenAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Gia hạn thời hạn nộp hồ sơ khi kỳ đang Open (bắt buộc kèm lý do).</summary>
    [HttpPost("{id:guid}/extend-deadline")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> ExtendDeadline(Guid id, [FromBody] ExtendDeadlineRequest request, CancellationToken ct)
    {
        var result = await _service.ExtendDeadlineAsync(id, new ExtendDeadlineCommand(request.NewDeadlineUtc, request.Reason), ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Đóng tiếp nhận hồ sơ của kỳ (Open -> Closed, tự đóng các vị trí Published).</summary>
    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> Close(Guid id, CancellationToken ct)
    {
        var result = await _service.CloseAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator] Lưu trữ kỳ thực tập (Closed -> Archived, chỉ khi hết hồ sơ chờ và đợt thực tập chưa xong).</summary>
    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinator)]
    [ProducesResponseType(typeof(PeriodResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodResponse>> Archive(Guid id, CancellationToken ct)
    {
        var result = await _service.ArchiveAsync(id, ct);
        return Ok(result.ToResponse());
    }
}
