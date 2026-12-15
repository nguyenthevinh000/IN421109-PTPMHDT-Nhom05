using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Tests.Integration;

public class TimetableExportApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Student_ExportsOnlyRegisteredSectionsForTheirPeriod()
    {
        var periodId = await SeedTimetableAsync();
        var token = await LoginAsync("0024417865@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/timetable/export.ics?periodId={periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        var calendar = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/calendar");
        response.Content.Headers.ContentDisposition?.DispositionType.Should().Be("attachment");
        response.Content.Headers.ContentDisposition?.FileName.Should().Contain(periodId.ToString());
        calendar.Should().Contain("BEGIN:VCALENDAR");
        calendar.Should().Contain("BEGIN:VEVENT");
        calendar.Should().Contain("REGISTERED-");
        calendar.Should().NotContain("CANCELLED-");

        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);
        using var adminRequest = new HttpRequestMessage(
            HttpMethod.Get, $"/api/timetable/export.ics?periodId={periodId}");
        adminRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminResponse = await _client.SendAsync(adminRequest);
        adminResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task TimetableExport_RequiresStudentAuthentication()
    {
        var response = await _client.GetAsync($"/api/timetable/export.ics?periodId={Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<Guid> SeedTimetableAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
        var student = await db.Users.SingleAsync(user => user.Email == "0024417865@student.dthu.edu.vn");
        var unique = Guid.NewGuid().ToString("N")[..8];
        var course = Course.Create($"ICS{unique}", "Calendar Test Course", 3);
        var startsAt = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var period = RegistrationPeriod.Create("ICS Test Period", startsAt, startsAt.AddDays(13));
        var registeredSection = CourseSection.Create(
            course.Id, period.Id, $"REGISTERED-{unique}", "Calendar Lecturer", 30);
        registeredSection.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "Room A"));
        var cancelledSection = CourseSection.Create(
            course.Id, period.Id, $"CANCELLED-{unique}", "Calendar Lecturer", 30);
        cancelledSection.AddSlot(ScheduleSlot.Create(DayOfWeek.Tuesday, 4, 6, "Room B"));
        var registeredEnrollment = Enrollment.Create(student.Id, registeredSection.Id, DateTime.UtcNow);
        var cancelledEnrollment = Enrollment.Create(student.Id, cancelledSection.Id, DateTime.UtcNow);
        db.Enrollments.Add(registeredEnrollment);
        db.Enrollments.Add(cancelledEnrollment);
        db.Entry(cancelledEnrollment).Property(enrollment => enrollment.Status).CurrentValue =
            EnrollmentStatus.Cancelled;
        db.AddRange(course, period, registeredSection, cancelledSection);
        await db.SaveChangesAsync();

        return period.Id;
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthResult>())!.AccessToken;
    }
}
