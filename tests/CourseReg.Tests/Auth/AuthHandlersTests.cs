using CourseReg.Application.Auth;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Auth;

public class AuthHandlersTests
{
    private readonly Mock<IUserAccountStore> _users = new();
    private readonly Mock<IRefreshTokenStore> _refreshTokens = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IJwtTokenService> _jwt = new();

    public AuthHandlersTests()
    {
        _jwt.SetupGet(x => x.RefreshTokenDays).Returns(7);
        _jwt.Setup(x => x.GenerateAccessToken(It.IsAny<UserAccount>()))
            .Returns(("access-token", DateTime.UtcNow.AddHours(1)));
        _jwt.Setup(x => x.GenerateRefreshToken()).Returns("refresh-token-1");
    }

    [Fact]
    public async Task Register_ValidCommand_HashesPasswordCreatesStudentAndSavesRefreshToken()
    {
        var created = new UserAccount(Guid.NewGuid(), "sv01@dthu.edu.vn", "Student One", "0024410001", "argon2-hash", "Student");
        _users.Setup(x => x.EmailExistsAsync("sv01@dthu.edu.vn", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _users.Setup(x => x.StudentCodeExistsAsync("0024410001", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _hasher.Setup(x => x.Hash("Password123!")).Returns("argon2-hash");
        _users.Setup(x => x.CreateStudentAsync("sv01@dthu.edu.vn", "Student One", "0024410001", "argon2-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var handler = new RegisterCommandHandler(_users.Object, _refreshTokens.Object, _hasher.Object, _jwt.Object);
        var result = await handler.HandleAsync(new RegisterCommand(" SV01@dthu.edu.vn ", "Password123!", " Student One ", "0024410001"));

        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token-1");
        _refreshTokens.Verify(x => x.AddAsync(It.Is<RefreshToken>(t => t.UserId == created.Id && t.Token == "refresh-token-1"), It.IsAny<CancellationToken>()), Times.Once);
        _refreshTokens.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_DuplicateEmailOrShortPassword_ThrowsDomainException()
    {
        var handler = new RegisterCommandHandler(_users.Object, _refreshTokens.Object, _hasher.Object, _jwt.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new RegisterCommand("sv@dthu.edu.vn", "short", "Name", "001")))
            .Should().ThrowAsync<DomainException>();

        _users.Setup(x => x.EmailExistsAsync("dup@dthu.edu.vn", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await FluentActions.Invoking(() => handler.HandleAsync(new RegisterCommand("dup@dthu.edu.vn", "Password123!", "Name", "001")))
            .Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Login_InvalidPassword_ThrowsUnauthorizedAccessException()
    {
        var user = new UserAccount(Guid.NewGuid(), "sv@dthu.edu.vn", "SV", "001", "stored-hash", "Student");
        _users.Setup(x => x.FindByEmailAsync("sv@dthu.edu.vn", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(x => x.Verify("wrong", "stored-hash")).Returns(false);

        var handler = new LoginCommandHandler(_users.Object, _refreshTokens.Object, _hasher.Object, _jwt.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new LoginCommand("sv@dthu.edu.vn", "wrong")))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Refresh_ActiveToken_RevokesOldAndIssuesNewPair()
    {
        var user = new UserAccount(Guid.NewGuid(), "sv@dthu.edu.vn", "SV", "001", "hash", "Student");
        var now = DateTime.UtcNow;
        var existing = RefreshToken.Create(user.Id, "old-token", now.AddDays(5), now);

        _refreshTokens.Setup(x => x.FindByTokenAsync("old-token", It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _users.Setup(x => x.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _jwt.Setup(x => x.GenerateRefreshToken()).Returns("new-token");

        var handler = new RefreshCommandHandler(_users.Object, _refreshTokens.Object, _jwt.Object);
        var result = await handler.HandleAsync(new RefreshCommand("old-token"));

        existing.RevokedAt.Should().NotBeNull();
        existing.IsActive(DateTime.UtcNow).Should().BeFalse();
        result.RefreshToken.Should().Be("new-token");
        _refreshTokens.Verify(x => x.AddAsync(It.Is<RefreshToken>(t => t.Token == "new-token"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_RevokedToken_ThrowsUnauthorizedAccessException()
    {
        var now = DateTime.UtcNow;
        var revoked = RefreshToken.Create(Guid.NewGuid(), "revoked-token", now.AddDays(5), now);
        revoked.Revoke(now);

        _refreshTokens.Setup(x => x.FindByTokenAsync("revoked-token", It.IsAny<CancellationToken>())).ReturnsAsync(revoked);

        var handler = new RefreshCommandHandler(_users.Object, _refreshTokens.Object, _jwt.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new RefreshCommand("revoked-token")))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
