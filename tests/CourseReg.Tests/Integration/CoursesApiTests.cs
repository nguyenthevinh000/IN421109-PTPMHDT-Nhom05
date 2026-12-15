using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Common;
using CourseReg.Application.Courses;
using CourseReg.API.Controllers;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;

namespace CourseReg.Tests.Integration;

public class CoursesApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Admin_CreatesReadsUpdatesManagesPrerequisitesAndDeletesCourses()
    {
        var token = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);
        var beforeList = await _client.GetFromJsonAsync<PagedResult<CourseDto>>("/api/courses?page=1&pageSize=1");
        var initialTotal = beforeList!.TotalCount;
        var firstCode = $"INT{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var prerequisiteCode = $"PRE{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var prerequisiteResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/courses",
            new CreateCourseCommand(prerequisiteCode, "Programming Fundamentals", 3),
            token);
        prerequisiteResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var prerequisite = (await prerequisiteResponse.Content.ReadFromJsonAsync<CourseDto>())!;

        var createResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/courses",
            new CreateCourseCommand(firstCode, "Software Development", 3),
            token);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var course = (await createResponse.Content.ReadFromJsonAsync<CourseDto>())!;

        var listResponse = await _client.GetAsync("/api/courses?page=1&pageSize=1");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<CourseDto>>();
        page!.Items.Should().ContainSingle();
        page.Page.Should().Be(1);
        page.PageSize.Should().Be(1);
        page.TotalCount.Should().Be(initialTotal + 2);

        var duplicateResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/courses",
            new CreateCourseCommand(firstCode.ToLowerInvariant(), "Duplicate", 3),
            token);
        duplicateResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        duplicateResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        var prerequisiteAddResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            $"/api/courses/{course.Id}/prerequisites",
            new AddPrerequisiteRequest(prerequisite.Id),
            token);
        prerequisiteAddResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedCourse = (await prerequisiteAddResponse.Content.ReadFromJsonAsync<CourseDto>())!;
        updatedCourse.PrerequisiteCourseIds.Should().Contain(prerequisite.Id);

        var selfPrerequisiteResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            $"/api/courses/{course.Id}/prerequisites",
            new AddPrerequisiteRequest(course.Id),
            token);
        selfPrerequisiteResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        selfPrerequisiteResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        var updateResponse = await SendAsAdminAsync(
            HttpMethod.Put,
            $"/api/courses/{course.Id}",
            new UpdateCourseRequest(firstCode, "Advanced Software Development", 4),
            token);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updateResponse.Content.ReadFromJsonAsync<CourseDto>())!.Name
            .Should().Be("Advanced Software Development");

        var getResponse = await _client.GetAsync($"/api/courses/{course.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await getResponse.Content.ReadFromJsonAsync<CourseDto>())!.Id.Should().Be(course.Id);

        var deleteCourseResponse = await SendAsAdminAsync(
            HttpMethod.Delete, $"/api/courses/{course.Id}", null, token);
        deleteCourseResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deletePrerequisiteResponse = await SendAsAdminAsync(
            HttpMethod.Delete, $"/api/courses/{prerequisite.Id}", null, token);
        deletePrerequisiteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Student_CannotCreateCourses()
    {
        var token = await LoginAsync("0024417865@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var response = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/courses",
            new CreateCourseCommand("DENIED1", "Unauthorized Course", 3),
            token);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    private async Task<HttpResponseMessage> SendAsAdminAsync(
        HttpMethod method,
        string path,
        object? body,
        string token)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await _client.SendAsync(request);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthResult>())!.AccessToken;
    }
}
