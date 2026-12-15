using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseReg.API.Controllers;
using CourseReg.Application.Auth;
using CourseReg.Application.Common;
using CourseReg.Application.CourseSections;
using CourseReg.Application.RegistrationPeriods;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Tests.Integration;

public class SectionsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Seed_IsIdempotentAndIncludesCoursesPeriodsSectionsAndSchedules()
    {
        var countsBefore = await ReadSeedCountsAsync();

        await DbSeeder.SeedAsync(factory.Services);

        var countsAfter = await ReadSeedCountsAsync();
        countsBefore.Should().BeEquivalentTo(countsAfter);
        countsAfter.Courses.Should().BeGreaterThanOrEqualTo(5);
        countsAfter.CoursesWithPrerequisites.Should().BeGreaterThanOrEqualTo(5);
        countsAfter.Periods.Should().BeGreaterThanOrEqualTo(2);
        countsAfter.Sections.Should().BeGreaterThanOrEqualTo(8);
        countsAfter.SectionsWithSchedules.Should().BeGreaterThanOrEqualTo(8);
    }

    [Fact]
    public async Task Admin_CreatesReadsUpdatesAndDeletesPeriodsAndSections()
    {
        var token = await LoginAsync(DbSeeder.DefaultAdminEmail, DbSeeder.DefaultAdminPassword);
        var initialPeriods = await _client.GetFromJsonAsync<IReadOnlyList<RegistrationPeriodDto>>(
            "/api/registration-periods");
        initialPeriods.Should().NotBeNullOrEmpty();
        var seededSectionPage = await _client.GetFromJsonAsync<PagedResult<CourseSectionDto>>(
            "/api/sections?page=1&pageSize=1");
        var seededSection = seededSectionPage!.Items.Single();

        var unique = Guid.NewGuid().ToString("N")[..8];
        var startsAt = new DateTime(2027, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodCreate = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/registration-periods",
            new RegistrationPeriodRequest($"Test period {unique}", startsAt, startsAt.AddMonths(4)),
            token);
        periodCreate.StatusCode.Should().Be(HttpStatusCode.Created);
        var period = (await periodCreate.Content.ReadFromJsonAsync<RegistrationPeriodDto>())!;

        var periodUpdate = await SendAsAdminAsync(
            HttpMethod.Put,
            $"/api/registration-periods/{period.Id}",
            new RegistrationPeriodRequest($"Updated period {unique}", startsAt, startsAt.AddMonths(5)),
            token);
        periodUpdate.StatusCode.Should().Be(HttpStatusCode.OK);
        (await periodUpdate.Content.ReadFromJsonAsync<RegistrationPeriodDto>())!.Name
            .Should().Be($"Updated period {unique}");

        var slot = new ScheduleSlotRequest(DayOfWeek.Monday, 1, 3, "B1.101");
        var sectionRequest = new CourseSectionRequest(
            seededSection.CourseId,
            period.Id,
            $"TEST-{unique}",
            "Test Lecturer",
            35,
            slot);
        var sectionCreate = await SendAsAdminAsync(HttpMethod.Post, "/api/sections", sectionRequest, token);
        sectionCreate.StatusCode.Should().Be(HttpStatusCode.Created);
        var section = (await sectionCreate.Content.ReadFromJsonAsync<CourseSectionDto>())!;
        section.Slots.Should().ContainSingle();

        var filteredPage = await _client.GetFromJsonAsync<PagedResult<CourseSectionDto>>(
            $"/api/sections?periodId={period.Id}&courseId={seededSection.CourseId}&page=1&pageSize=1");
        filteredPage!.TotalCount.Should().Be(1);
        filteredPage.Items.Single().Id.Should().Be(section.Id);

        var sectionUpdate = await SendAsAdminAsync(
            HttpMethod.Put,
            $"/api/sections/{section.Id}",
            sectionRequest with
            {
                Lecturer = "Updated Lecturer",
                ScheduleSlot = new ScheduleSlotRequest(DayOfWeek.Tuesday, 4, 6, "C1.204")
            },
            token);
        sectionUpdate.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedSection = (await sectionUpdate.Content.ReadFromJsonAsync<CourseSectionDto>())!;
        updatedSection.Lecturer.Should().Be("Updated Lecturer");
        updatedSection.Slots.Single().DayOfWeek.Should().Be(DayOfWeek.Tuesday);

        var sectionDelete = await SendAsAdminAsync(
            HttpMethod.Delete, $"/api/sections/{section.Id}", null, token);
        sectionDelete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var periodDelete = await SendAsAdminAsync(
            HttpMethod.Delete, $"/api/registration-periods/{period.Id}", null, token);
        periodDelete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Student_CannotCreatePeriodsOrSections()
    {
        var token = await LoginAsync("0024417865@student.dthu.edu.vn", DbSeeder.DefaultStudentPassword);
        var periodResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/registration-periods",
            new RegistrationPeriodRequest(
                "Unauthorized period",
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(30)),
            token);
        periodResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var sectionResponse = await SendAsAdminAsync(
            HttpMethod.Post,
            "/api/sections",
            new CourseSectionRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "DENIED-01",
                "Unauthorized Lecturer",
                30,
                new ScheduleSlotRequest(DayOfWeek.Monday, 1, 3, "B1.101")),
            token);
        sectionResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<(int Courses, int CoursesWithPrerequisites, int Periods, int Sections, int SectionsWithSchedules)>
        ReadSeedCountsAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();
        var courses = await db.Courses.Include(course => course.Prerequisites).ToListAsync();
        var sections = await db.CourseSections.Include(section => section.Slots).ToListAsync();
        return (
            courses.Count,
            courses.Count(course => course.Prerequisites.Count > 0),
            await db.RegistrationPeriods.CountAsync(),
            sections.Count,
            sections.Count(section => section.Slots.Count > 0));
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
