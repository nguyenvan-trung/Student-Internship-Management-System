using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Services.Auth;

public sealed record LoginCommand(string Email, string Password);
public sealed record RefreshTokenCommand(string RefreshToken);
public sealed record LogoutCommand(string RefreshToken);

public sealed record AuthUserInfo(Guid Id, string Email, string FullName, UserRole Role, bool IsActive);
public sealed record AuthResult(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc, AuthUserInfo User);

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default);
    Task<AuthResult> RefreshAsync(RefreshTokenCommand command, CancellationToken cancellationToken = default);
    Task LogoutAsync(LogoutCommand command, CancellationToken cancellationToken = default);
}

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtGenerator,
        IClock clock,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _jwtGenerator = jwtGenerator;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResult> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !_passwordHasher.Verify(user, command.Password, user.PasswordHash))
            throw new UnauthorizedException("Email hoặc mật khẩu không đúng.", "invalid_credentials");

        if (!user.IsActive)
            throw new ForbiddenException("Tài khoản đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.", "account_disabled");

        var now = _clock.UtcNow;
        var tokens = _jwtGenerator.GenerateTokens(user, now);

        var refreshTokenEntity = RefreshToken.Create(
            user.Id,
            tokens.RefreshTokenHash,
            tokens.RefreshTokenExpiresAtUtc,
            now);

        await _refreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResult(tokens, user);
    }

    public async Task<AuthResult> RefreshAsync(RefreshTokenCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            throw new UnauthorizedException("Refresh token không hợp lệ.", "invalid_refresh_token");

        var now = _clock.UtcNow;
        var tokenHash = _jwtGenerator.HashRefreshToken(command.RefreshToken);
        var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null || !existingToken.IsActive(now))
            throw new UnauthorizedException("Refresh token không hợp lệ hoặc đã hết hạn.", "invalid_refresh_token");

        var user = await _users.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null)
            throw new UnauthorizedException("Không tìm thấy người dùng.", "invalid_refresh_token");

        if (!user.IsActive)
        {
            existingToken.Revoke(now);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new ForbiddenException("Tài khoản đã bị khóa.", "account_disabled");
        }

        // Token rotation: revoke old token and issue new pair
        var newTokens = _jwtGenerator.GenerateTokens(user, now);
        existingToken.Revoke(now, newTokens.RefreshTokenHash);

        var newRefreshEntity = RefreshToken.Create(
            user.Id,
            newTokens.RefreshTokenHash,
            newTokens.RefreshTokenExpiresAtUtc,
            now);

        await _refreshTokens.AddAsync(newRefreshEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResult(newTokens, user);
    }

    public async Task LogoutAsync(LogoutCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
            return;

        var tokenHash = _jwtGenerator.HashRefreshToken(command.RefreshToken);
        var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existingToken is null)
            return;

        existingToken.Revoke(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static AuthResult MapResult(GeneratedTokens tokens, User user) =>
        new(
            tokens.AccessToken,
            tokens.RefreshToken,
            tokens.AccessTokenExpiresAtUtc,
            new AuthUserInfo(user.Id, user.Email, user.FullName, user.Role, user.IsActive));
}
