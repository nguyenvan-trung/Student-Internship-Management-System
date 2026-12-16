using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Application.Services.Reports;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Tags("14. Reports & Dashboard (Tổng hợp KPI, tỷ lệ, điểm TB, nhật ký muộn & xuất file — S05-S10)")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _service;

    public ReportsController(IReportService service) => _service = service;

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Tổng hợp toàn bộ số liệu Dashboard theo bộ lọc (không giới hạn 1 trang).</summary>
    [HttpGet("dashboard")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(DashboardReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardReportDto>> GetDashboard(
        [FromQuery] Guid? periodId = null,
        [FromQuery] Guid? companyId = null,
        [FromQuery] string? organization = null,
        [FromQuery] Guid? trainingProgramId = null,
        [FromQuery] DateTimeOffset? fromUtc = null,
        [FromQuery] DateTimeOffset? toUtc = null,
        CancellationToken ct = default)
    {
        var filter = new DashboardReportFilter(periodId, companyId, organization, trainingProgramId, fromUtc, toUtc);
        var result = await _service.GetDashboardAsync(filter, ct);
        return Ok(result);
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Xuất kết quả báo cáo sau lọc theo định dạng csv, json hoặc xml (S10).</summary>
    [HttpGet("dashboard/export")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    public async Task<IActionResult> ExportDashboard(
        [FromQuery] string format = "csv",
        [FromQuery] Guid? periodId = null,
        [FromQuery] Guid? companyId = null,
        [FromQuery] string? organization = null,
        [FromQuery] Guid? trainingProgramId = null,
        [FromQuery] DateTimeOffset? fromUtc = null,
        [FromQuery] DateTimeOffset? toUtc = null,
        CancellationToken ct = default)
    {
        var filter = new DashboardReportFilter(periodId, companyId, organization, trainingProgramId, fromUtc, toUtc);
        var file = await _service.ExportDashboardAsync(filter, format, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
