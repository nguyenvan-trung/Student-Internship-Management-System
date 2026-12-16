using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Application.Services.Xml;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/xml")]
[Tags("15. XML / XSD Exchange (Xuất, kiểm tra XSD và nhập hồ sơ thực tập — S01, S02, S03)")]
public sealed class XmlController : ControllerBase
{
    private readonly IInternshipXmlService _xmlService;

    public XmlController(IInternshipXmlService xmlService) => _xmlService = xmlService;

    /// <summary>[Authenticated] Tải lược đồ XSD chuẩn (S02) dùng để kiểm tra tệp XML hồ sơ thực tập.</summary>
    [HttpGet("schema")]
    [Authorize]
    [Produces("application/xml")]
    public IActionResult GetSchema()
    {
        var xsd = _xmlService.GetXsdSchema();
        return Content(xsd, "application/xml", Encoding.UTF8);
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Xuất hồ sơ đợt thực tập ra XML chuẩn theo XSD (S01).</summary>
    [HttpGet("placements/{placementId:guid}/export")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [Produces("application/xml")]
    public async Task<IActionResult> ExportPlacement(Guid placementId, CancellationToken ct)
    {
        var xml = await _xmlService.ExportPlacementXmlAsync(placementId, ct);
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", $"placement-{placementId}.xml");
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Kiểm tra XSD trước khi ghi và nhập hồ sơ thực tập từ XML body trong 1 giao dịch nguyên tử (S01, S03).</summary>
    [HttpPost("placements/import")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [Consumes("application/xml", "text/xml", "text/plain")]
    [ProducesResponseType(typeof(XmlImportResultDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<XmlImportResultDto>> ImportPlacement(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var xmlContent = await reader.ReadToEndAsync(ct);

        var result = await _xmlService.ImportPlacementXmlAsync(xmlContent, ct);
        return Created($"/api/v1/placements/{result.PlacementId}", result);
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Tải lên tệp .xml (multipart/form-data), kiểm tra XSD và nhập nguyên tử (S01, S03).</summary>
    [HttpPost("placements/import-file")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(XmlImportResultDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<XmlImportResultDto>> ImportPlacementFile(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { code = "xml_file_empty", message = "Vui lòng chọn tệp .xml hợp lệ." });

        if (file.Length > 2 * 1024 * 1024)
            return BadRequest(new { code = "xml_file_too_large", message = "Tệp XML vượt quá giới hạn 2 MB." });

        using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
        var xmlContent = await reader.ReadToEndAsync(ct);

        var result = await _xmlService.ImportPlacementXmlAsync(xmlContent, ct);
        return Created($"/api/v1/placements/{result.PlacementId}", result);
    }
}
