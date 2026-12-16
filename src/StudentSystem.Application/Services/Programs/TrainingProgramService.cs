using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Programs;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Programs;

public sealed record CreateTrainingProgramCommand(string Code, string Name, string Faculty);
public sealed record UpdateTrainingProgramCommand(string Name, string Faculty);
public sealed record UpdateStudentProfileCommand(string? StudentCode, Guid? TrainingProgramId);

public sealed record TrainingProgramDto(Guid Id, string Code, string Name, string Faculty, DateTimeOffset CreatedAtUtc);
public sealed record StudentProfileDto(
    Guid Id,
    string Email,
    string FullName,
    string? StudentCode,
    Guid? TrainingProgramId,
    string? TrainingProgramCode,
    string? TrainingProgramName,
    bool IsActive);

public interface ITrainingProgramService
{
    Task<IReadOnlyList<TrainingProgramDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TrainingProgramDto> CreateAsync(CreateTrainingProgramCommand command, CancellationToken cancellationToken = default);
    Task<TrainingProgramDto> UpdateAsync(Guid id, UpdateTrainingProgramCommand command, CancellationToken cancellationToken = default);

    Task<PagedResult<StudentProfileDto>> GetStudentsAsync(string? keyword, Guid? trainingProgramId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<StudentProfileDto> GetStudentByIdAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<StudentProfileDto> UpdateStudentProfileAsync(Guid studentId, UpdateStudentProfileCommand command, CancellationToken cancellationToken = default);
}

public sealed class TrainingProgramService : ITrainingProgramService
{
    private readonly ITrainingProgramRepository _programs;
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public TrainingProgramService(
        ITrainingProgramRepository programs,
        IUserRepository users,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _programs = programs;
        _users = users;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<TrainingProgramDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _programs.GetAllAsync(cancellationToken);
        return list.Select(Map).ToList();
    }

    public async Task<TrainingProgramDto> CreateAsync(CreateTrainingProgramCommand command, CancellationToken cancellationToken = default)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        if (await _programs.ExistsByCodeAsync(code, cancellationToken))
            throw new ConflictException($"Mã chương trình đào tạo '{code}' đã tồn tại.", "program_code_exists");

        var program = TrainingProgram.Create(code, command.Name, command.Faculty, _clock.UtcNow);
        await _programs.AddAsync(program, cancellationToken);
        await _audit.RecordAsync(_currentUser.UserId, nameof(TrainingProgram), program.Id, "CreateTrainingProgram", $"Code={code}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(program);
    }

    public async Task<TrainingProgramDto> UpdateAsync(Guid id, UpdateTrainingProgramCommand command, CancellationToken cancellationToken = default)
    {
        var program = await _programs.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy chương trình đào tạo.", "program_not_found");

        program.Update(command.Name, command.Faculty);
        await _audit.RecordAsync(_currentUser.UserId, nameof(TrainingProgram), program.Id, "UpdateTrainingProgram", null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(program);
    }

    public async Task<PagedResult<StudentProfileDto>> GetStudentsAsync(
        string? keyword, Guid? trainingProgramId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _users.GetPagedStudentsAsync(keyword, trainingProgramId, page, pageSize, cancellationToken);
        var programs = (await _programs.GetAllAsync(cancellationToken)).ToDictionary(p => p.Id);

        var dtos = items.Select(u => MapStudent(u, programs)).ToList();
        return new PagedResult<StudentProfileDto>(dtos, page, pageSize, total);
    }

    public async Task<StudentProfileDto> GetStudentByIdAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(studentId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy sinh viên.", "student_not_found");

        if (user.Role != UserRole.Student)
            throw new NotFoundException("Không tìm thấy sinh viên.", "student_not_found");

        if (_currentUser.Role == UserRole.Student && _currentUser.UserId != studentId)
            throw new ForbiddenException("Bạn không có quyền xem hồ sơ sinh viên khác.", "idor_forbidden");

        var programs = (await _programs.GetAllAsync(cancellationToken)).ToDictionary(p => p.Id);
        return MapStudent(user, programs);
    }

    public async Task<StudentProfileDto> UpdateStudentProfileAsync(Guid studentId, UpdateStudentProfileCommand command, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(studentId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy sinh viên.", "student_not_found");

        if (!string.IsNullOrWhiteSpace(command.StudentCode))
        {
            var normalized = command.StudentCode.Trim().ToUpperInvariant();
            if (await _users.ExistsByStudentCodeAsync(normalized, excludeUserId: studentId, cancellationToken))
                throw new ConflictException($"Mã sinh viên '{normalized}' đã được sử dụng.", "student_code_exists");
        }

        if (command.TrainingProgramId.HasValue)
        {
            var prog = await _programs.GetByIdAsync(command.TrainingProgramId.Value, cancellationToken)
                ?? throw new NotFoundException("Không tìm thấy chương trình đào tạo.", "program_not_found");
            _ = prog;
        }

        user.UpdateStudentProfile(command.StudentCode, command.TrainingProgramId);
        await _audit.RecordAsync(_currentUser.UserId, nameof(User), user.Id, "UpdateStudentProfile", $"StudentCode={user.StudentCode}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var programs = (await _programs.GetAllAsync(cancellationToken)).ToDictionary(p => p.Id);
        return MapStudent(user, programs);
    }

    private static TrainingProgramDto Map(TrainingProgram p) =>
        new(p.Id, p.Code, p.Name, p.Faculty, p.CreatedAtUtc);

    private static StudentProfileDto MapStudent(User u, Dictionary<Guid, TrainingProgram> programs)
    {
        TrainingProgram? prog = null;
        if (u.TrainingProgramId.HasValue)
            programs.TryGetValue(u.TrainingProgramId.Value, out prog);

        return new StudentProfileDto(
            u.Id, u.Email, u.FullName, u.StudentCode, u.TrainingProgramId, prog?.Code, prog?.Name, u.IsActive);
    }
}
