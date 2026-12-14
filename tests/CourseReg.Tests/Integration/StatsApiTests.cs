using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Stats;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Tests.Integration;

public class StatsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task StatsEndpoints_RequireAdminRole()
    {
        var unauth = await _client.GetAsync("/api/stats/sections");
        unauth.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var studentToken = await LoginAsync("0024417794@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        using var forbiddenReq = new HttpRequestMessage(HttpMethod.Get, "/api/stats/courses");
        forbiddenReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var forbiddenRes = await _client.SendAsync(forbiddenReq);
        forbiddenRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_GetsAccurateSectionAndCourseStats_FilteredByPeriod()
    {
        Guid period1Id;
        Guid period2Id;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var students = await db.Users.Where(u => u.StudentCode != null).Take(3).ToListAsync();

            var oop = Course.Create("IN4211", "Object-Oriented Software Development", 3);
            var dbCourse = Course.Create("IN3010", "Database Systems", 3);

            var period1 = RegistrationPeriod.Create("HK1 2026-2027", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(10));
            var period2 = RegistrationPeriod.Create("HK2 2026-2027", DateTime.UtcNow.AddDays(30), DateTime.UtcNow.AddDays(40));
            period1Id = period1.Id;
            period2Id = period2.Id;

            var sec1 = CourseSection.Create(oop.Id, period1.Id, "IN4211-01", "ThS. Kiet", 4);
            var sec2 = CourseSection.Create(oop.Id, period1.Id, "IN4211-02", "ThS. Kiet", 4);
            var sec3 = CourseSection.Create(dbCourse.Id, period2.Id, "IN3010-01", "TS. Binh", 10);

            var e1 = Enrollment.Create(students[0].Id, sec1.Id, DateTime.UtcNow);
            var e2 = Enrollment.Create(students[1].Id, sec1.Id, DateTime.UtcNow);
            var e3 = Enrollment.Create(students[2].Id, sec2.Id, DateTime.UtcNow);

            db.Courses.AddRange(oop, dbCourse);
            db.RegistrationPeriods.AddRange(period1, period2);
            db.CourseSections.AddRange(sec1, sec2, sec3);
            db.Enrollments.AddRange(e1, e2, e3);
            await db.SaveChangesAsync();
        }

        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);

        using var secReq = new HttpRequestMessage(HttpMethod.Get, $"/api/stats/sections?periodId={period1Id}");
        secReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var secRes = await _client.SendAsync(secReq);
        secRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var secStats = await secRes.Content.ReadFromJsonAsync<List<SectionEnrollmentStatDto>>();

        secStats.Should().HaveCount(2);
        secStats![0].SectionCode.Should().Be("IN4211-01");
        secStats[0].RegisteredCount.Should().Be(2);
        secStats[0].FillRatePercent.Should().Be(50.0);
        secStats[1].SectionCode.Should().Be("IN4211-02");
        secStats[1].RegisteredCount.Should().Be(1);
        secStats[1].FillRatePercent.Should().Be(25.0);

        using var courseReq = new HttpRequestMessage(HttpMethod.Get, $"/api/stats/courses?periodId={period1Id}");
        courseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var courseRes = await _client.SendAsync(courseReq);
        courseRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var courseStats = await courseRes.Content.ReadFromJsonAsync<List<CourseEnrollmentStatDto>>();

        courseStats.Should().ContainSingle();
        courseStats![0].CourseCode.Should().Be("IN4211");
        courseStats[0].SectionCount.Should().Be(2);
        courseStats[0].TotalCapacity.Should().Be(8);
        courseStats[0].TotalRegistered.Should().Be(3);
        courseStats[0].FillRatePercent.Should().Be(37.5);

        using var p2Req = new HttpRequestMessage(HttpMethod.Get, $"/api/stats/courses?periodId={period2Id}");
        p2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var p2Res = await _client.SendAsync(p2Req);
        var p2Stats = await p2Res.Content.ReadFromJsonAsync<List<CourseEnrollmentStatDto>>();
        p2Stats.Should().ContainSingle(c => c.CourseCode == "IN3010" && c.TotalRegistered == 0);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }
}
