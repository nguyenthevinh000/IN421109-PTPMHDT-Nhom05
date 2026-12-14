using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;

namespace CourseReg.Application.Auth;

public record RegisterCommand(string Email, string Password, string FullName, string StudentCode);

public class RegisterCommandHandler(
    IUserAccountStore users,
    IRefreshTokenStore refreshTokens,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokens)
{
    public async Task<AuthResult> HandleAsync(RegisterCommand command, CancellationToken ct = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var fullName = command.FullName?.Trim() ?? string.Empty;
        var studentCode = command.StudentCode?.Trim().ToUpperInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("A valid email address is required.");
        if (string.IsNullOrEmpty(command.Password) || command.Password.Length < 8)
            throw new DomainException("Password must be at least 8 characters long.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");
        if (string.IsNullOrWhiteSpace(studentCode))
            throw new DomainException("Student code is required.");

        if (await users.EmailExistsAsync(email, ct))
            throw new DomainException("Email is already registered.");
        if (await users.StudentCodeExistsAsync(studentCode, ct))
            throw new DomainException("Student code is already registered.");

        var passwordHash = passwordHasher.Hash(command.Password);
        var user = await users.CreateStudentAsync(email, fullName, studentCode, passwordHash, ct);

        var now = DateTime.UtcNow;
        var (accessToken, expiresAt) = jwtTokens.GenerateAccessToken(user);
        var rawRefreshToken = jwtTokens.GenerateRefreshToken();
        var refreshEntity = RefreshToken.Create(
            user.Id,
            rawRefreshToken,
            now.AddDays(jwtTokens.RefreshTokenDays),
            now);

        await refreshTokens.AddAsync(refreshEntity, ct);
        await refreshTokens.SaveChangesAsync(ct);

        return new AuthResult(accessToken, rawRefreshToken, expiresAt);
    }
}
