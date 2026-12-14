using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Common;
using CourseReg.Application.Students;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;

namespace CourseReg.Tests.Integration;

public class StudentsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task UnauthenticatedRequest_Returns401Unauthorized()
    {
        var response = await _client.GetAsync("/api/students");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task StudentRole_AccessingStudentsEndpoint_Returns403Forbidden()
    {
        var token = await LoginAsync("0024417794@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/students");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task AdminRole_ListsPagedSeededStudents_CreatesAndGetsById_WithoutExposingPasswordHash()
    {
        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);

        using var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/students?page=1&pageSize=5");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var listRes = await _client.SendAsync(listReq);

        listRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var rawJson = await listRes.Content.ReadAsStringAsync();
        rawJson.Should().NotContainEquivalentOf("passwordHash");
        rawJson.Should().NotContain("$argon2id");

        var page = await listRes.Content.ReadFromJsonAsync<PagedResult<StudentDto>>();
        page!.TotalCount.Should().BeGreaterThanOrEqualTo(10);
        page.Items.Should().HaveCount(5);
        page.Page.Should().Be(1);
        page.PageSize.Should().Be(5);

        var suffix = Guid.NewGuid().ToString("N")[..6];
        using var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/students")
        {
            Content = JsonContent.Create(new CreateStudentCommand(
                $"created_{suffix}@student.dthu.edu.vn",
                "StudentPass123!",
                "Le Van Moi",
                $"00249{suffix}"))
        };
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createRes = await _client.SendAsync(createReq);

        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<StudentDto>();
        created!.Email.Should().Be($"created_{suffix}@student.dthu.edu.vn");

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/students/{created.Id}");
        getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var getRes = await _client.SendAsync(getReq);
        getRes.StatusCode.Should().Be(HttpStatusCode.OK);

        using var notFoundReq = new HttpRequestMessage(HttpMethod.Get, $"/api/students/{Guid.NewGuid()}");
        notFoundReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var notFoundRes = await _client.SendAsync(notFoundReq);
        notFoundRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }
}
