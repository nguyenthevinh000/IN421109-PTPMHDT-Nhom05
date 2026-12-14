using CourseReg.Domain.Entities;

namespace CourseReg.Application.Auth;

public record UserAccount(
    Guid Id,
    string Email,
    string FullName,
    string? StudentCode,
    string PasswordHash,
    string Role);

public record AuthResult(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt);

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(UserAccount user);
    string GenerateRefreshToken();
    int RefreshTokenDays { get; }
}

public interface IUserAccountStore
{
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<bool> StudentCodeExistsAsync(string studentCode, CancellationToken ct = default);
    Task<UserAccount> CreateStudentAsync(
        string email,
        string fullName,
        string studentCode,
        string passwordHash,
        CancellationToken ct = default);
}

public interface IRefreshTokenStore
{
    Task<RefreshToken?> FindByTokenAsync(string token, CancellationToken ct = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
