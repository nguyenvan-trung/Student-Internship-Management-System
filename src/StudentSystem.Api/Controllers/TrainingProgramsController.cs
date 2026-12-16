using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Contracts;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Api.Mapping;
using StudentSystem.Application.Services.Programs;

namespace StudentSystem.Api.Controllers;

[ApiController]
[Route("api/v1/training-programs")]
[Tags("11. Training Programs & Students (Chương trình đào tạo & Hồ sơ sinh viên — S20)")]
public sealed class TrainingProgramsController : ControllerBase
{
    private readonly ITrainingProgramService _service;

    public TrainingProgramsController(ITrainingProgramService service) => _service = service;

    /// <summary>[Authenticated] Lấy danh sách chương trình đào tạo.</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<TrainingProgramResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TrainingProgramResponse>>> GetAll(CancellationToken ct)
    {
        var result = await _service.GetAllAsync(ct);
        return Ok(result.Select(x => x.ToResponse()).ToList());
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Tạo chương trình đào tạo mới.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(TrainingProgramResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TrainingProgramResponse>> Create([FromBody] CreateTrainingProgramRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(new CreateTrainingProgramCommand(request.Code, request.Name, request.Faculty), ct);
        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Cập nhật chương trình đào tạo.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(TrainingProgramResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TrainingProgramResponse>> Update(Guid id, [FromBody] UpdateTrainingProgramRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, new UpdateTrainingProgramCommand(request.Name, request.Faculty), ct);
        return Ok(result.ToResponse());
    }
}

[ApiController]
[Route("api/v1/students")]
[Tags("11. Training Programs & Students (Chương trình đào tạo & Hồ sơ sinh viên — S20)")]
public sealed class StudentsController : ControllerBase
{
    private readonly ITrainingProgramService _service;

    public StudentsController(ITrainingProgramService service) => _service = service;

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Danh sách sinh viên kèm mã SV và chương trình đào tạo.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(PagedResponse<StudentProfileResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StudentProfileResponse>>> GetStudents(
        [FromQuery] string? keyword = null,
        [FromQuery] Guid? trainingProgramId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _service.GetStudentsAsync(keyword, trainingProgramId, page, pageSize, ct);
        return Ok(result.ToPagedResponse(x => x.ToResponse()));
    }

    /// <summary>[Vai trò: Student (chính chủ) | Coordinator | Admin] Xem chi tiết hồ sơ sinh viên.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(StudentProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentProfileResponse>> GetStudentById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetStudentByIdAsync(id, ct);
        return Ok(result.ToResponse());
    }

    /// <summary>[Vai trò: InternshipCoordinator | SystemAdministrator] Cập nhật mã sinh viên và chương trình đào tạo.</summary>
    [HttpPut("{id:guid}/profile")]
    [Authorize(Policy = AuthorizationPolicies.RequireCoordinatorOrAdmin)]
    [ProducesResponseType(typeof(StudentProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentProfileResponse>> UpdateProfile(Guid id, [FromBody] UpdateStudentProfileRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateStudentProfileAsync(id, new UpdateStudentProfileCommand(request.StudentCode, request.TrainingProgramId), ct);
        return Ok(result.ToResponse());
    }
}
