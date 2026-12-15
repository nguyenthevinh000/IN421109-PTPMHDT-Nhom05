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

    [Fact]
    public async Task StudentEnrollingWhenSectionIsFull_GetsWaitlistedStatus()
    {
        Guid sectionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var course = Course.Create($"CAP{suffix}", $"Cap Course {suffix}", 3);
            var period = RegistrationPeriod.Create($"Cap Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var section = CourseSection.Create(course.Id, period.Id, $"CAP{suffix}-01", "Lecturer", 1);

            db.Courses.Add(course);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.Add(section);
            await db.SaveChangesAsync();
            sectionId = section.Id;
        }

        var token1 = await LoginAsync("0024417794@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var first = await PostEnrollAsync(token1, sectionId);
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstDto = await first.Content.ReadFromJsonAsync<EnrollmentDto>();
        firstDto!.Status.Should().Be(EnrollmentStatus.Registered);

        var token2 = await LoginAsync("0024417865@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var second = await PostEnrollAsync(token2, sectionId);
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var secondDto = await second.Content.ReadFromJsonAsync<EnrollmentDto>();
        secondDto!.Status.Should().Be(EnrollmentStatus.Waitlisted);
    }

    [Fact]
    public async Task StudentCannotEnrollWithScheduleConflict_Returns400ProblemDetails()
    {
        Guid section1Id;
        Guid section2Id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var course1 = Course.Create($"SC1{suffix}", $"Course 1 {suffix}", 3);
            var course2 = Course.Create($"SC2{suffix}", $"Course 2 {suffix}", 3);
            var period = RegistrationPeriod.Create($"Conflict Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var section1 = CourseSection.Create(course1.Id, period.Id, $"SC1{suffix}-01", "Lecturer A", 30);
            section1.AddSlot(ScheduleSlot.Create(DayOfWeek.Wednesday, 2, 4, "B101"));
            var section2 = CourseSection.Create(course2.Id, period.Id, $"SC2{suffix}-01", "Lecturer B", 30);
            section2.AddSlot(ScheduleSlot.Create(DayOfWeek.Wednesday, 3, 5, "B102"));

            db.Courses.AddRange(course1, course2);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.AddRange(section1, section2);
            await db.SaveChangesAsync();
            section1Id = section1.Id;
            section2Id = section2.Id;
        }

        var token = await LoginAsync("0024417924@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        (await PostEnrollAsync(token, section1Id)).StatusCode.Should().Be(HttpStatusCode.Created);

        var conflictRes = await PostEnrollAsync(token, section2Id);
        conflictRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        conflictRes.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task StudentCannotEnrollWithoutPassingPrerequisites_Returns400ProblemDetails()
    {
        Guid sectionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var student = await userManager.FindByEmailAsync("0024410102@student.dthu.edu.vn");

            var suffix = Guid.NewGuid().ToString("N")[..8];
            var prereq = Course.Create($"PRE{suffix}", $"Prereq {suffix}", 3);
            var target = Course.Create($"ADV{suffix}", $"Advanced {suffix}", 3);
            target.AddPrerequisite(prereq.Id);

            var period = RegistrationPeriod.Create($"Prereq Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var section = CourseSection.Create(target.Id, period.Id, $"ADV{suffix}-01", "Lecturer", 30);

            db.Courses.AddRange(prereq, target);
            db.CompletedCourses.Add(CompletedCourse.Create(student!.Id, prereq.Id, 3.5m));
            db.RegistrationPeriods.Add(period);
            db.CourseSections.Add(section);
            await db.SaveChangesAsync();
            sectionId = section.Id;
        }

        var token = await LoginAsync("0024410102@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var response = await PostEnrollAsync(token, sectionId);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task StudentCannotEnrollSameCourseTwiceInSamePeriod_Returns400ProblemDetails()
    {
        Guid section1Id;
        Guid section2Id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var course = Course.Create($"DUP{suffix}", $"Duplicate {suffix}", 3);
            var period = RegistrationPeriod.Create($"Dup Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var section1 = CourseSection.Create(course.Id, period.Id, $"DUP{suffix}-01", "Lecturer 1", 30);
            section1.AddSlot(ScheduleSlot.Create(DayOfWeek.Thursday, 1, 2, "C101"));
            var section2 = CourseSection.Create(course.Id, period.Id, $"DUP{suffix}-02", "Lecturer 2", 30);
            section2.AddSlot(ScheduleSlot.Create(DayOfWeek.Friday, 1, 2, "C102"));

            db.Courses.Add(course);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.AddRange(section1, section2);
            await db.SaveChangesAsync();
            section1Id = section1.Id;
            section2Id = section2.Id;
        }

        var token = await LoginAsync("0024410103@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        (await PostEnrollAsync(token, section1Id)).StatusCode.Should().Be(HttpStatusCode.Created);

        var dupRes = await PostEnrollAsync(token, section2Id);
        dupRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        dupRes.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task CancelAndRbac_Enforces403ForNonOwnerAndAllowsAdminCancelAndReEnroll()
    {
        Guid sectionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var course = Course.Create($"RB{suffix}", $"RBAC Course {suffix}", 3);
            var period = RegistrationPeriod.Create($"RB Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
            var section = CourseSection.Create(course.Id, period.Id, $"RB{suffix}-01", "Lecturer", 30);

            db.Courses.Add(course);
            db.RegistrationPeriods.Add(period);
            db.CourseSections.Add(section);
            await db.SaveChangesAsync();
            sectionId = section.Id;
        }

        var student1Token = await LoginAsync("0024410104@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var student2Token = await LoginAsync("0024410105@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);

        var enrollRes = await PostEnrollAsync(student1Token, sectionId);
        enrollRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var enrollment = await enrollRes.Content.ReadFromJsonAsync<EnrollmentDto>();

        using var studentListReq = new HttpRequestMessage(HttpMethod.Get, $"/api/sections/{sectionId}/enrollments");
        studentListReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student1Token);
        (await _client.SendAsync(studentListReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var otherCancelReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/enrollments/{enrollment!.Id}");
        otherCancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student2Token);
        var otherCancelRes = await _client.SendAsync(otherCancelReq);
        otherCancelRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var adminCancelReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/enrollments/{enrollment.Id}");
        adminCancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        (await _client.SendAsync(adminCancelReq)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var reEnrollRes = await PostEnrollAsync(student1Token, sectionId);
        reEnrollRes.StatusCode.Should().Be(HttpStatusCode.Created);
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

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }
}
