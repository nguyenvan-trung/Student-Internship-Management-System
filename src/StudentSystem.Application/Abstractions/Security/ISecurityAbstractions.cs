using StudentSystem.Domain.Users;

namespace StudentSystem.Application.Abstractions.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    string Email { get; }
    UserRole Role { get; }
}

public interface IPasswordHasher
{
    string Hash(User user, string plainPassword);
    bool Verify(User user, string plainPassword, string passwordHash);
}

public sealed record GeneratedTokens(
    string AccessToken,
    string RefreshToken,
    string RefreshTokenHash,
    DateTimeOffset AccessTokenExpiresAtUtc,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public interface IJwtTokenGenerator
{
    GeneratedTokens GenerateTokens(User user, DateTimeOffset nowUtc);
    string HashRefreshToken(string rawRefreshToken);
}
