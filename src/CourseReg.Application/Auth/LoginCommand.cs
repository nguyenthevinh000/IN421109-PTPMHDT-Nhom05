using CourseReg.Domain.Entities;

namespace CourseReg.Application.Auth;

public record LoginCommand(string Email, string Password);

public class LoginCommandHandler(
    IUserAccountStore users,
    IRefreshTokenStore refreshTokens,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokens)
{
    public async Task<AuthResult> HandleAsync(LoginCommand command, CancellationToken ct = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(command.Password))
            throw new UnauthorizedAccessException("Invalid email or password.");

        var user = await users.FindByEmailAsync(email, ct);
        if (user is null || !passwordHasher.Verify(command.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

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
