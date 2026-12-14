using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private RefreshToken() { }

    public static RefreshToken Create(Guid userId, string token, DateTime expiresAt, DateTime now)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User id is required.");
        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("Refresh token value is required.");
        if (expiresAt <= now)
            throw new DomainException("Refresh token expiry must be in the future.");

        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Token = token.Trim(),
            ExpiresAt = expiresAt,
            CreatedAt = now
        };
    }

    public bool IsActive(DateTime now) => RevokedAt is null && now < ExpiresAt;

    public void Revoke(DateTime now)
    {
        if (RevokedAt is not null)
            return;
        RevokedAt = now;
    }
}
