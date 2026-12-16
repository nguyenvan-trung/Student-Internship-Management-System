using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Application.Common;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Users;

public sealed record CreateUserCommand(
    string Email,
    string FullName,
    string Password,
    UserRole Role,
    string? StudentCode = null,
    Guid? TrainingProgramId = null,
    Guid? CompanyId = null);

public sealed record UpdateUserStatusCommand(bool IsActive, string? Reason);

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    string? StudentCode = null,
    Guid? TrainingProgramId = null,
    Guid? CompanyId = null);

public interface IUserService
{
    Task<UserDto> GetMeAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<UserDto>> GetAllAsync(int page, int pageSize, UserRole? role, bool? isActive, CancellationToken cancellationToken = default);
    Task<UserDto> CreateUserAsync(CreateUserCommand command, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateStatusAsync(Guid userId, UpdateUserStatusCommand command, CancellationToken cancellationToken = default);
}

public sealed class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly AuditHelper _audit;
    private readonly IUnitOfWork _unitOfWork;

    public UserService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        ICurrentUser currentUser,
        IClock clock,
        AuditHelper audit,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserDto> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(_currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thông tin tài khoản hiện tại.", "user_not_found");

        return Map(user);
    }

    public async Task<PagedResult<UserDto>> GetAllAsync(
        int page, int pageSize, UserRole? role, bool? isActive, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _users.GetPagedAsync(page, pageSize, role, isActive, cancellationToken);
        return new PagedResult<UserDto>(items.Select(Map).ToList(), page, pageSize, total);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await _users.ExistsByEmailAsync(normalizedEmail, cancellationToken))
            throw new ConflictException($"Email '{normalizedEmail}' đã tồn tại trong hệ thống.", "email_already_exists");

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 6)
            throw new BusinessRuleException("Mật khẩu phải có tối thiểu 6 ký tự.", "weak_password");

        if (!string.IsNullOrWhiteSpace(command.StudentCode))
        {
            var normalizedCode = command.StudentCode.Trim().ToUpperInvariant();
            if (await _users.ExistsByStudentCodeAsync(normalizedCode, null, cancellationToken))
                throw new ConflictException($"Mã sinh viên '{normalizedCode}' đã tồn tại.", "student_code_exists");
        }

        var now = _clock.UtcNow;
        var tempUser = User.Create(normalizedEmail, command.FullName, "placeholder", command.Role, now,
            studentCode: command.StudentCode, trainingProgramId: command.TrainingProgramId, companyId: command.CompanyId);
        var hash = _passwordHasher.Hash(tempUser, command.Password);
        var user = User.Create(normalizedEmail, command.FullName, hash, command.Role, now, tempUser.Id,
            studentCode: command.StudentCode, trainingProgramId: command.TrainingProgramId, companyId: command.CompanyId);

        await _users.AddAsync(user, cancellationToken);
        await _audit.RecordAsync(_currentUser.UserId, nameof(User), user.Id, "CreateUser", $"Role={user.Role}", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(user);
    }

    public async Task<UserDto> UpdateStatusAsync(Guid userId, UpdateUserStatusCommand command, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản người dùng.", "user_not_found");

        if (user.Id == _currentUser.UserId && !command.IsActive)
            throw new BusinessRuleException("Không thể tự khóa tài khoản Quản trị đang đăng nhập.", "cannot_disable_self");

        var now = _clock.UtcNow;
        user.SetActiveStatus(command.IsActive);

        // FR-01: Revoke all active refresh tokens immediately when locking account
        if (!command.IsActive)
        {
            var activeTokens = await _refreshTokens.GetActiveByUserIdAsync(user.Id, now, cancellationToken);
            foreach (var token in activeTokens)
            {
                token.Revoke(now);
            }
        }

        var action = command.IsActive ? "UnlockUser" : "LockUser";
        await _audit.RecordAsync(_currentUser.UserId, nameof(User), user.Id, action, command.Reason, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(user);
    }

    private static UserDto Map(User u) =>
        new(u.Id, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAtUtc, u.StudentCode, u.TrainingProgramId, u.CompanyId);
}
