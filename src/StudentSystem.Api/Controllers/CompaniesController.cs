using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Companies;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/companies")]
[Tags("10. Companies (Danh mục doanh nghiệp & sức chứa — S21, S22)")]
public sealed class CompaniesController : ControllerBase
{
    private readonly ICompanyService _service;

    public CompaniesController(ICompanyService service) => _service = service;

    /// <summary>[Authenticated] Lấy danh sách doanh nghiệp kèm sức chứa và số suất đã duyệt.</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<CompanyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompanyResponse>>> GetAll([FromQuery] string? keyword = null, CancellationToken ct = default)
    {
        var result = await _service.GetAllAsync(keyword, ct);
        return Ok(result.Select(x => x.ToResponse()).ToList());
    }

    /// <summary>[Authenticated] Xem chi tiết một doanh nghiệp.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Tạo mới doanh nghiệp kèm mã riêng và sức chứa.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CompanyResponse>> Create([FromBody] CreateCompanyRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(
            new CreateCompanyCommand(request.Code, request.Name, request.Address, request.ContactEmail, request.Capacity), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Cập nhật thông tin và sức chứa doanh nghiệp.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyResponse>> Update(Guid id, [FromBody] UpdateCompanyRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(
            id, new UpdateCompanyCommand(request.Name, request.Address, request.ContactEmail, request.Capacity), ct);
        return Ok(result.ToResponse());
    }
}
