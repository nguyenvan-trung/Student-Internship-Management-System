using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Audit;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/audit-logs")]
[Tags("9. Audit Logs (Nhật ký nghiệp vụ chỉ đọc — SystemAdministrator & InternshipCoordinator)")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _service;

    public AuditLogsController(IAuditLogService service) => _service = service;

    /// <summary>[Vai trò: SystemAdministrator | InternshipCoordinator] Tra cứu nhật ký nghiệp vụ (chỉ đọc, phân trang).</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(PagedResponse<AuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AuditLogResponse>>> Search(
        [FromQuery] string? entityType = null,
        [FromQuery] Guid? entityId = null,
        [FromQuery] Guid? actorId = null,
        [FromQuery] DateTimeOffset? fromUtc = null,
        [FromQuery] DateTimeOffset? toUtc = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _service.SearchAsync(
            new SearchAuditLogsQuery(entityType, entityId, actorId, fromUtc, toUtc, page, pageSize), ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }
}
