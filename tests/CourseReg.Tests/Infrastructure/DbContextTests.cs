using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Tests.Infrastructure;

public class DbContextTests
{
    [Fact]
    public async Task SavesAndLoadsCoursePrerequisitesAndSectionSlots()
    {
        var dbName = $"coursereg-test-{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<CourseRegDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var prereq = Course.Create("IN1001", "Programming Fundamentals", 3);
        var course = Course.Create("IN4211", "Object-Oriented Software Development", 3);
        course.AddPrerequisite(prereq.Id);

        var period = RegistrationPeriod.Create(
            "HK1 2026-2027",
            new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc));

        var section = CourseSection.Create(course.Id, period.Id, "IN4211-01", "ThS. Nguyen Tuan Kiet", 50);
        section.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "B1.204"));
        section.AddSlot(ScheduleSlot.Create(DayOfWeek.Thursday, 7, 9, "PM.02"));

        await using (var writeCtx = new CourseRegDbContext(options))
        {
            writeCtx.Courses.AddRange(prereq, course);
            writeCtx.RegistrationPeriods.Add(period);
            writeCtx.CourseSections.Add(section);
            await writeCtx.SaveChangesAsync();
        }

        await using var readCtx = new CourseRegDbContext(options);

        var loadedCourse = await readCtx.Courses
            .Include(c => c.Prerequisites)
            .SingleAsync(c => c.Id == course.Id);
        loadedCourse.Prerequisites.Should().ContainSingle(p => p.PrerequisiteCourseId == prereq.Id);

        var loadedSection = await readCtx.CourseSections
            .Include(s => s.Slots)
            .SingleAsync(s => s.Id == section.Id);
        loadedSection.Slots.Should().HaveCount(2);
        loadedSection.Slots.Should().Contain(s => s.DayOfWeek == DayOfWeek.Monday && s.Room == "B1.204");
        loadedSection.Slots.Should().Contain(s => s.DayOfWeek == DayOfWeek.Thursday && s.Room == "PM.02");
    }
}
