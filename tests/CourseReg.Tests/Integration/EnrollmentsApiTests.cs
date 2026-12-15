using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Tests.Integration;

public class EnrollmentsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task UnauthenticatedRequest_Returns401Unauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/enrollments",
            new EnrollCommand(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StudentCanEnrollListAndCancelOwnEnrollment_AdminCanListSection()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        Course course;
        RegistrationPeriod period;
        CourseSection section;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            course = Course.Create($"CS{suffix}", $"Test Course {suffix}", 3);
            period = RegistrationPeriod.Create(
                $"Period {suffix}",
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1));
            section = CourseSection.Create(course.Id, period.Id, $"CS{suffix}-01", "Lecturer", 30);
            section.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "A101"));

            db.Courses.Add(course);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.Add(section);
            await db.SaveChangesAsync();
        }

        var token = await LoginAsync("0024417794@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        using var enrollRequest = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments")
        {
            Content = JsonContent.Create(new EnrollCommand(section.Id))
        };
        enrollRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var enrollResponse = await _client.SendAsync(enrollRequest);
        enrollResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var enrollment = await enrollResponse.Content.ReadFromJsonAsync<EnrollmentDto>();
        enrollment.Should().NotBeNull();

        using var myRequest = new HttpRequestMessage(HttpMethod.Get, "/api/enrollments/my");
        myRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var myResponse = await _client.SendAsync(myRequest);
        myResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);
        using var listRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/sections/{section.Id}/enrollments");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var listResponse = await _client.SendAsync(listRequest);
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var cancelRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/enrollments/{enrollment!.Id}");
        cancelRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var cancelResponse = await _client.SendAsync(cancelRequest);
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task StudentCannotEnrollOutsideOpenPeriod_Returns400ProblemDetails()
    {
        Guid sectionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var course = Course.Create($"OLD{suffix}", $"Closed Course {suffix}", 3);
            var period = RegistrationPeriod.Create(
                $"Closed Period {suffix}",
                DateTime.UtcNow.AddDays(-3),
                DateTime.UtcNow.AddDays(-1));
            var section = CourseSection.Create(course.Id, period.Id, $"OLD{suffix}-01", "Lecturer", 30);

            db.Courses.Add(course);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.Add(section);
            await db.SaveChangesAsync();
            sectionId = section.Id;
        }

        var token = await LoginAsync("0024410101@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments")
        {
            Content = JsonContent.Create(new EnrollCommand(sectionId))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }
}
