using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Rules;
using FluentAssertions;

namespace CourseReg.Tests.Enrollments;

public class EnrollmentRuleTests
{
    [Fact]
    public void RegistrationPeriodOpenRule_OutsidePeriod_ThrowsDomainException()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var period = RegistrationPeriod.Create(
            "Period",
            now.AddDays(-1),
            now.AddHours(-1));
        var context = CreateContext(period, now);

        FluentActions.Invoking(() => new RegistrationPeriodOpenRule().Validate(context))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void SectionCapacityRule_WhenFull_ThrowsDomainException()
    {
        var now = DateTime.UtcNow;
        var period = RegistrationPeriod.Create("Period", now.AddDays(-1), now.AddDays(1));
        var context = CreateContext(period, now) with { RegisteredCount = 1 };

        FluentActions.Invoking(() => new SectionCapacityRule().Validate(context))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void ScheduleConflictRule_WhenConflictExists_ThrowsDomainException()
    {
        var now = DateTime.UtcNow;
        var period = RegistrationPeriod.Create("Period", now.AddDays(-1), now.AddDays(1));
        var context = CreateContext(period, now) with { HasScheduleConflict = true };

        FluentActions.Invoking(() => new ScheduleConflictRule().Validate(context))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void PrerequisiteRule_WhenPrerequisiteIsMissing_ThrowsDomainException()
    {
        var now = DateTime.UtcNow;
        var period = RegistrationPeriod.Create("Period", now.AddDays(-1), now.AddDays(1));
        var context = CreateContext(period, now) with { PrerequisitesMet = false };

        FluentActions.Invoking(() => new PrerequisiteRule().Validate(context))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void DuplicateCourseRule_WhenAlreadyRegistered_ThrowsDomainException()
    {
        var now = DateTime.UtcNow;
        var period = RegistrationPeriod.Create("Period", now.AddDays(-1), now.AddDays(1));
        var context = CreateContext(period, now) with { AlreadyRegisteredForCourse = true };

        FluentActions.Invoking(() => new DuplicateCourseRule().Validate(context))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void AllRules_WhenValid_DoNotThrow()
    {
        var now = DateTime.UtcNow;
        var period = RegistrationPeriod.Create("Period", now.AddDays(-1), now.AddDays(1));
        var context = CreateContext(period, now);
        IEnrollmentRule[] rules =
        [
            new RegistrationPeriodOpenRule(),
            new SectionCapacityRule(),
            new ScheduleConflictRule(),
            new PrerequisiteRule(),
            new DuplicateCourseRule()
        ];

        var act = () =>
        {
            foreach (var rule in rules)
                rule.Validate(context);
        };

        act.Should().NotThrow();
    }

    [Fact]
    public void ScheduleConflictChecker_OverlappingSameDaySlots_ReturnsTrue()
    {
        var courseId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var target = CourseSection.Create(courseId, periodId, "CS101-01", "Lecturer A", 30);
        target.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "A101"));

        var existing = CourseSection.Create(Guid.NewGuid(), periodId, "CS102-01", "Lecturer B", 30);
        existing.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 3, 5, "B202"));

        ScheduleConflictChecker.HasConflict(target, [existing]).Should().BeTrue();
    }

    [Fact]
    public void ScheduleConflictChecker_AdjacentOrDifferentDaySlots_ReturnsFalse()
    {
        var periodId = Guid.NewGuid();
        var target = CourseSection.Create(Guid.NewGuid(), periodId, "CS101-01", "Lecturer A", 30);
        target.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "A101"));

        var sameDayAfter = CourseSection.Create(Guid.NewGuid(), periodId, "CS102-01", "Lecturer B", 30);
        sameDayAfter.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 4, 6, "A102"));

        var otherDay = CourseSection.Create(Guid.NewGuid(), periodId, "CS103-01", "Lecturer C", 30);
        otherDay.AddSlot(ScheduleSlot.Create(DayOfWeek.Tuesday, 1, 3, "A103"));

        ScheduleConflictChecker.HasConflict(target, [sameDayAfter, otherDay]).Should().BeFalse();
    }

    [Fact]
    public void PrerequisiteChecker_ChecksMinimumPassingScoreAndMissingCourses()
    {
        var studentId = Guid.NewGuid();
        var prereq1 = Course.Create("CS100", "Intro", 3);
        var prereq2 = Course.Create("MA101", "Calculus", 3);
        var target = Course.Create("CS201", "Data Structures", 3);
        target.AddPrerequisite(prereq1.Id);
        target.AddPrerequisite(prereq2.Id);

        var passedBoth = new[]
        {
            CompletedCourse.Create(studentId, prereq1.Id, 4.0m),
            CompletedCourse.Create(studentId, prereq2.Id, 7.5m)
        };
        PrerequisiteChecker.AreMet(target, passedBoth).Should().BeTrue();

        var failedOne = new[]
        {
            CompletedCourse.Create(studentId, prereq1.Id, 3.9m),
            CompletedCourse.Create(studentId, prereq2.Id, 8.0m)
        };
        PrerequisiteChecker.AreMet(target, failedOne).Should().BeFalse();

        var missingOne = new[]
        {
            CompletedCourse.Create(studentId, prereq1.Id, 8.0m)
        };
        PrerequisiteChecker.AreMet(target, missingOne).Should().BeFalse();
    }

    private static EnrollmentRuleContext CreateContext(RegistrationPeriod period, DateTime now)
    {
        var course = Course.Create("CS101", "Introduction to Computing", 3);
        var section = CourseSection.Create(course.Id, period.Id, "CS101-01", "Lecturer", 1);
        return new EnrollmentRuleContext(
            period,
            section,
            course,
            Guid.NewGuid(),
            0,
            false,
            true,
            false,
            now);
    }
}
