using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Tests.Integration;

public class EnrollmentsWaitlistApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task WaitlistFlow_EnrollsWaitlistedOnFull_AndAutoPromotesEarliestOnCancel()
    {
        Guid mainSectionId;
        Guid conflictSectionId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var period = RegistrationPeriod.Create($"WL Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var mainCourse = Course.Create($"WL1{suffix}", $"Waitlist Course 1 {suffix}", 3);
            var otherCourse = Course.Create($"WL2{suffix}", $"Waitlist Course 2 {suffix}", 3);

            var mainSection = CourseSection.Create(mainCourse.Id, period.Id, $"WL1{suffix}-01", "Lecturer 1", 1);
            mainSection.AddSlot(ScheduleSlot.Create(DayOfWeek.Tuesday, 1, 3, "D101"));

            var conflictSection = CourseSection.Create(otherCourse.Id, period.Id, $"WL2{suffix}-01", "Lecturer 2", 1);
            conflictSection.AddSlot(ScheduleSlot.Create(DayOfWeek.Tuesday, 2, 4, "D102"));

            db.RegistrationPeriods.Add(period);
            db.Courses.AddRange(mainCourse, otherCourse);
            db.CourseSections.AddRange(mainSection, conflictSection);
            await db.SaveChangesAsync();

            mainSectionId = mainSection.Id;
            conflictSectionId = conflictSection.Id;
        }

        var s1Token = await RegisterStudentAsync("wl1");
        var s2Token = await RegisterStudentAsync("wl2");
        var s3Token = await RegisterStudentAsync("wl3");
        var s4Token = await RegisterStudentAsync("wl4");

        // S1 registers -> Registered (section now full, capacity = 1)
        var r1 = await PostEnrollAsync(s1Token, mainSectionId);
        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        var e1 = (await r1.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        e1.Status.Should().Be(EnrollmentStatus.Registered);

        // S2 enrolls -> Waitlisted (earliest)
        var r2 = await PostEnrollAsync(s2Token, mainSectionId);
        r2.StatusCode.Should().Be(HttpStatusCode.Created);
        var e2 = (await r2.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        e2.Status.Should().Be(EnrollmentStatus.Waitlisted);

        // Waitlisted enrollment cannot generate QR yet -> 400
        using var waitlistedQrReq = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments/{e2.Id}/qr");
        waitlistedQrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s2Token);
        (await _client.SendAsync(waitlistedQrReq)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // S3 enrolls -> Waitlisted (second in line)
        await Task.Delay(20);
        var r3 = await PostEnrollAsync(s3Token, mainSectionId);
        r3.StatusCode.Should().Be(HttpStatusCode.Created);
        var e3 = (await r3.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        e3.Status.Should().Be(EnrollmentStatus.Waitlisted);

        // S4 registers in conflictSection, then tries to waitlist in mainSection -> 400 schedule conflict
        (await PostEnrollAsync(s4Token, conflictSectionId)).StatusCode.Should().Be(HttpStatusCode.Created);
        var r4Conflict = await PostEnrollAsync(s4Token, mainSectionId);
        r4Conflict.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        r4Conflict.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        // S1 cancels -> S2 automatically promoted to Registered, S3 remains Waitlisted
        using var cancelReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/enrollments/{e1.Id}");
        cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s1Token);
        (await _client.SendAsync(cancelReq)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var s2Mine = await GetMyEnrollmentsAsync(s2Token);
        s2Mine.Should().ContainSingle(x => x.Id == e2.Id && x.Status == EnrollmentStatus.Registered);

        var s3Mine = await GetMyEnrollmentsAsync(s3Token);
        s3Mine.Should().ContainSingle(x => x.Id == e3.Id && x.Status == EnrollmentStatus.Waitlisted);

        // Promoted S2 can now generate QR -> 200 OK
        using var promotedQrReq = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments/{e2.Id}/qr");
        promotedQrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s2Token);
        (await _client.SendAsync(promotedQrReq)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> PostEnrollAsync(string token, Guid sectionId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments")
        {
            Content = JsonContent.Create(new EnrollCommand(sectionId))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private async Task<IReadOnlyList<EnrollmentDto>> GetMyEnrollmentsAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/enrollments/my");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<IReadOnlyList<EnrollmentDto>>())!;
    }

    private async Task<string> RegisterStudentAsync(string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterCommand(
            $"{prefix}_{suffix}@student.dthu.edu.vn",
            DbSeeder.DefaultStudentPassword,
            $"Student {prefix}",
            $"99{suffix}"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }
}
