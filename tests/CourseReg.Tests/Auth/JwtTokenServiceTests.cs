using System.IdentityModel.Tokens.Jwt;
using CourseReg.Application.Auth;
using CourseReg.Infrastructure.Auth;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace CourseReg.Tests.Auth;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService(string secret = "super-secret-jwt-key-with-at-least-32-bytes!")
        => new(Options.Create(new JwtSettings
        {
            Secret = secret,
            Issuer = "CourseReg",
            Audience = "CourseReg",
            ExpiryMinutes = 60,
            RefreshTokenDays = 7
        }));

    [Fact]
    public void GenerateAccessToken_ContainsExpectedClaimsAndExpiry()
    {
        var service = CreateService();
        var user = new UserAccount(Guid.NewGuid(), "vinh@dthu.edu.vn", "Nguyen The Vinh", "0024417794", "hash", "Student");

        var (token, expiresAt) = service.GenerateAccessToken(user);

        expiresAt.Should().BeAfter(DateTime.UtcNow.AddMinutes(55));
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Issuer.Should().Be("CourseReg");
        jwt.Audiences.Should().Contain("CourseReg");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.ToString());
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == user.Email);
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "Student");
        jwt.Claims.Should().Contain(c => c.Type == "student_code" && c.Value == "0024417794");
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsUniqueUrlSafeTokens()
    {
        var service = CreateService();

        var t1 = service.GenerateRefreshToken();
        var t2 = service.GenerateRefreshToken();

        t1.Length.Should().BeGreaterThanOrEqualTo(64);
        t1.Should().NotBe(t2);
        t1.Should().NotContain("+").And.NotContain("/");
    }

    [Fact]
    public void GenerateAccessToken_ShortSecret_ThrowsInvalidOperationException()
    {
        var service = CreateService("too-short");
        var user = new UserAccount(Guid.NewGuid(), "a@b.com", "A", null, "hash", "Student");

        FluentActions.Invoking(() => service.GenerateAccessToken(user))
            .Should().Throw<InvalidOperationException>();
    }
}
