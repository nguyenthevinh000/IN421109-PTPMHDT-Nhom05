using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.Application.Auth;
using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Enrollments;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CourseReg.Tests.Integration;

public class EnrollmentsQrApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetAndVerifyQr_ValidEnrollment_SucceedsAndRejectsTamperedExpiredOrCancelled()
    {
        var sectionId = await SeedOpenSectionAsync();
        var student1Token = await LoginAsync("0024417794@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var student2Token = await LoginAsync("0024417865@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var adminToken = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);

        // Unauthenticated GET qr -> 401
        var unauthGet = await _client.GetAsync($"/api/enrollments/{Guid.NewGuid()}/qr");
        unauthGet.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Enroll as student 1
        using var enrollReq = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments")
        {
            Content = JsonContent.Create(new EnrollCommand(sectionId))
        };
        enrollReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student1Token);
        var enrollRes = await _client.SendAsync(enrollReq);
        enrollRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var enrollment = (await enrollRes.Content.ReadFromJsonAsync<EnrollmentDto>())!;

        // Other student cannot get QR -> 403
        using var otherQrReq = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments/{enrollment.Id}/qr");
        otherQrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student2Token);
        (await _client.SendAsync(otherQrReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Owner student gets QR -> 200
        using var qrReq = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments/{enrollment.Id}/qr");
        qrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student1Token);
        var qrRes = await _client.SendAsync(qrReq);
        qrRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var qrDto = (await qrRes.Content.ReadFromJsonAsync<EnrollmentQrDto>())!;
        qrDto.Token.Should().Contain(".");

        // Admin can also get QR -> 200
        using var adminQrReq = new HttpRequestMessage(HttpMethod.Get, $"/api/enrollments/{enrollment.Id}/qr");
        adminQrReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        (await _client.SendAsync(adminQrReq)).StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify valid QR -> 200
        using var verifyReq = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments/verify-qr")
        {
            Content = JsonContent.Create(new VerifyEnrollmentQrCommand(qrDto.Token))
        };
        verifyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var verifyRes = await _client.SendAsync(verifyReq);
        verifyRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var verified = (await verifyRes.Content.ReadFromJsonAsync<VerifiedEnrollmentQrDto>())!;
        verified.EnrollmentId.Should().Be(enrollment.Id);
        verified.CourseSectionId.Should().Be(sectionId);
        verified.Status.Should().Be(EnrollmentStatus.Registered);

        // Tampered QR -> 400 ProblemDetails
        var parts = qrDto.Token.Split('.');
        var tamperedToken = $"{parts[0]}.tamperedSignature";
        var tamperedRes = await PostVerifyAsync(adminToken, tamperedToken);
        tamperedRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        tamperedRes.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        // Expired QR signed with same secret -> 400 ProblemDetails
        using (var scope = factory.Services.CreateScope())
        {
            var qrSettings = scope.ServiceProvider.GetRequiredService<IOptions<QrSettings>>();
            var pastService = new QrTokenService(
                Options.Create(new QrSettings { Secret = qrSettings.Value.Secret, ExpiryMinutes = 5 }),
                new PastTimeProvider(DateTimeOffset.UtcNow.AddHours(-1)));
            var expiredToken = pastService.GenerateToken(enrollment.Id, enrollment.StudentId, enrollment.CourseSectionId).Token;

            var expiredRes = await PostVerifyAsync(adminToken, expiredToken);
            expiredRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            expiredRes.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        }

        // Cancel enrollment -> verify previously valid QR now returns 400 ProblemDetails
        using var cancelReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/enrollments/{enrollment.Id}");
        cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", student1Token);
        (await _client.SendAsync(cancelReq)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var cancelledVerifyRes = await PostVerifyAsync(adminToken, qrDto.Token);
        cancelledVerifyRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        cancelledVerifyRes.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    private async Task<HttpResponseMessage> PostVerifyAsync(string token, string qrToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/enrollments/verify-qr")
        {
            Content = JsonContent.Create(new VerifyEnrollmentQrCommand(qrToken))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(req);
    }

    private async Task<Guid> SeedOpenSectionAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var course = Course.Create($"QR{suffix}", $"QR Course {suffix}", 3);
        var period = RegistrationPeriod.Create($"QR Period {suffix}", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        var section = CourseSection.Create(course.Id, period.Id, $"QR{suffix}-01", "Lecturer", 30);

        db.Courses.Add(course);
        db.RegistrationPeriods.Add(period);
        db.CourseSections.Add(section);
        await db.SaveChangesAsync();
        return section.Id;
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, password));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResult>();
        return body!.AccessToken;
    }

    private sealed class PastTimeProvider(DateTimeOffset past) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => past;
    }
}
