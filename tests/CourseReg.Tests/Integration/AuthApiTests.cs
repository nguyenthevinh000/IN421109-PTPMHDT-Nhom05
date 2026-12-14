using System.Net;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using FluentAssertions;

namespace CourseReg.Tests.Integration;

public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_Login_Refresh_AndRejectReusedRefreshToken()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"sv_{suffix}@dthu.edu.vn";
        var studentCode = $"0024{suffix}";

        var registerRes = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterCommand(email, "SecurePass123!", "Nguyen Test", studentCode));
        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerBody = await registerRes.Content.ReadFromJsonAsync<AuthResult>();
        registerBody!.AccessToken.Should().NotBeNullOrWhiteSpace();
        registerBody.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var duplicateRes = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterCommand(email, "SecurePass123!", "Nguyen Test", studentCode + "X"));
        duplicateRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var wrongPassRes = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginCommand(email, "WrongPass123!"));
        wrongPassRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var loginRes = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginCommand(email, "SecurePass123!"));
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginBody = await loginRes.Content.ReadFromJsonAsync<AuthResult>();
        loginBody!.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var refreshRes = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshCommand(loginBody.RefreshToken));
        refreshRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshBody = await refreshRes.Content.ReadFromJsonAsync<AuthResult>();
        refreshBody!.RefreshToken.Should().NotBe(loginBody.RefreshToken);

        var reuseOldRes = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshCommand(loginBody.RefreshToken));
        reuseOldRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
