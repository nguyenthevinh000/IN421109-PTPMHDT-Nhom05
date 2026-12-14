using CourseReg.Domain.Entities;

namespace CourseReg.Application.Auth;

public record RefreshCommand(string RefreshToken);

public class RefreshCommandHandler(
    IUserAccountStore users,
    IRefreshTokenStore refreshTokens,
    IJwtTokenService jwtTokens)
{
    public async Task<AuthResult> HandleAsync(RefreshCommand command, CancellationToken ct = default)
    {
        var tokenValue = command.RefreshToken?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(tokenValue))
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var now = DateTime.UtcNow;
        var existing = await refreshTokens.FindByTokenAsync(tokenValue, ct);
        if (existing is null || !existing.IsActive(now))
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await users.FindByIdAsync(existing.UserId, ct)
            ?? throw new UnauthorizedAccessException("Account no longer exists.");

        existing.Revoke(now);

        var (accessToken, expiresAt) = jwtTokens.GenerateAccessToken(user);
        var newRawRefresh = jwtTokens.GenerateRefreshToken();
        var replacement = RefreshToken.Create(
            user.Id,
            newRawRefresh,
            now.AddDays(jwtTokens.RefreshTokenDays),
            now);

        await refreshTokens.AddAsync(replacement, ct);
        await refreshTokens.SaveChangesAsync(ct);

        return new AuthResult(accessToken, newRawRefresh, expiresAt);
    }
}
