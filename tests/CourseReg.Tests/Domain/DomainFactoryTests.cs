using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using FluentAssertions;

namespace CourseReg.Tests.Domain;

public class DomainFactoryTests
{
    [Fact]
    public void Course_Create_NormalizesCodeAndSetsProperties()
    {
        var course = Course.Create("  in4211 ", "  Object-Oriented Software Development ", 3);

        course.Id.Should().NotBeEmpty();
        course.Code.Should().Be("IN4211");
        course.Name.Should().Be("Object-Oriented Software Development");
        course.Credits.Should().Be(3);
        course.Prerequisites.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "Valid Name", 3)]
    [InlineData("   ", "Valid Name", 3)]
    [InlineData("IN4211", "", 3)]
    [InlineData("IN4211", "   ", 3)]
    [InlineData("IN4211", "Valid Name", 0)]
    [InlineData("IN4211", "Valid Name", -1)]
    [InlineData("IN4211", "Valid Name", 11)]
    public void Course_Create_InvalidInput_ThrowsDomainException(string code, string name, int credits)
    {
        var act = () => Course.Create(code, name, credits);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Course_AddPrerequisite_RejectsSelfAndDuplicate()
    {
        var course = Course.Create("IN4211", "OOP", 3);
        var prereqId = Guid.NewGuid();

        course.AddPrerequisite(prereqId);
        course.Prerequisites.Should().ContainSingle(p => p.CourseId == course.Id && p.PrerequisiteCourseId == prereqId);

        var addSelf = () => course.AddPrerequisite(course.Id);
        addSelf.Should().Throw<DomainException>();

        var addDuplicate = () => course.AddPrerequisite(prereqId);
        addDuplicate.Should().Throw<DomainException>();
    }

    [Fact]
    public void RegistrationPeriod_Create_ValidInput_Succeeds()
    {
        var start = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddDays(14);

        var period = RegistrationPeriod.Create("  HK1 2026-2027 ", start, end);

        period.Id.Should().NotBeEmpty();
        period.Name.Should().Be("HK1 2026-2027");
        period.StartsAt.Should().Be(start);
        period.EndsAt.Should().Be(end);
    }

    [Fact]
    public void RegistrationPeriod_Create_InvalidInput_ThrowsDomainException()
    {
        var start = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);

        FluentActions.Invoking(() => RegistrationPeriod.Create("  ", start, start.AddDays(1)))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => RegistrationPeriod.Create("HK1", start, start))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => RegistrationPeriod.Create("HK1", start, start.AddHours(-1)))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void ScheduleSlot_Create_ValidInput_Succeeds()
    {
        var slot = ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "  B1.204 ");

        slot.DayOfWeek.Should().Be(DayOfWeek.Monday);
        slot.StartPeriod.Should().Be(1);
        slot.EndPeriod.Should().Be(3);
        slot.Room.Should().Be("B1.204");
    }

    [Theory]
    [InlineData(0, 3, "B1.204")]
    [InlineData(1, 16, "B1.204")]
    [InlineData(5, 3, "B1.204")]
    [InlineData(1, 3, "")]
    [InlineData(1, 3, "   ")]
    public void ScheduleSlot_Create_InvalidInput_ThrowsDomainException(int start, int end, string room)
    {
        FluentActions.Invoking(() => ScheduleSlot.Create(DayOfWeek.Tuesday, start, end, room))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void CourseSection_CreateAndAddSlot_ValidInput_Succeeds()
    {
        var courseId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var section = CourseSection.Create(courseId, periodId, " in4211-01 ", "  ThS. Nguyen Tuan Kiet ", 50);
        var slot = ScheduleSlot.Create(DayOfWeek.Wednesday, 1, 4, "C2.101");

        section.AddSlot(slot);

        section.Id.Should().NotBeEmpty();
        section.CourseId.Should().Be(courseId);
        section.RegistrationPeriodId.Should().Be(periodId);
        section.Code.Should().Be("IN4211-01");
        section.Lecturer.Should().Be("ThS. Nguyen Tuan Kiet");
        section.Capacity.Should().Be(50);
        section.Slots.Should().ContainSingle().Which.Should().Be(slot);
    }

    [Theory]
    [InlineData("", "Lecturer", 40)]
    [InlineData("   ", "Lecturer", 40)]
    [InlineData("IN4211-01", "", 40)]
    [InlineData("IN4211-01", "   ", 40)]
    [InlineData("IN4211-01", "Lecturer", 0)]
    [InlineData("IN4211-01", "Lecturer", -5)]
    public void CourseSection_Create_InvalidInput_ThrowsDomainException(string code, string lecturer, int capacity)
    {
        FluentActions.Invoking(() => CourseSection.Create(Guid.NewGuid(), Guid.NewGuid(), code, lecturer, capacity))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void Enrollment_Create_SetsRegisteredStatus()
    {
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var now = new DateTime(2026, 8, 5, 10, 0, 0, DateTimeKind.Utc);

        var enrollment = Enrollment.Create(studentId, sectionId, now);

        enrollment.Id.Should().NotBeEmpty();
        enrollment.StudentId.Should().Be(studentId);
        enrollment.CourseSectionId.Should().Be(sectionId);
        enrollment.Status.Should().Be(EnrollmentStatus.Registered);
        enrollment.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void Enrollment_Create_EmptyIds_ThrowsDomainException()
    {
        var now = DateTime.UtcNow;
        FluentActions.Invoking(() => Enrollment.Create(Guid.Empty, Guid.NewGuid(), now))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => Enrollment.Create(Guid.NewGuid(), Guid.Empty, now))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void CompletedCourse_Create_ValidAndInvalidScores()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        var completed = CompletedCourse.Create(studentId, courseId, 8.5m);
        completed.Id.Should().NotBeEmpty();
        completed.StudentId.Should().Be(studentId);
        completed.CourseId.Should().Be(courseId);
        completed.Score.Should().Be(8.5m);

        FluentActions.Invoking(() => CompletedCourse.Create(studentId, courseId, -0.1m))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => CompletedCourse.Create(studentId, courseId, 10.1m))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => CompletedCourse.Create(Guid.Empty, courseId, 7m))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => CompletedCourse.Create(studentId, Guid.Empty, 7m))
            .Should().Throw<DomainException>();
    }
}
