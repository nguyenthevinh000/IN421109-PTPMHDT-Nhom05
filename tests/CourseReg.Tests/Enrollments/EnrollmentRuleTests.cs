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
