using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;
using CourseReg.Domain.Rules;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Enrollments;

public class EnrollmentHandlersTests
{
    private readonly Mock<IEnrollmentRepository> _repository = new();
    private readonly IEnrollmentRule[] _rules =
    [
        new RegistrationPeriodOpenRule(),
        new SectionCapacityRule(),
        new ScheduleConflictRule(),
        new PrerequisiteRule(),
        new DuplicateCourseRule()
    ];

    [Fact]
    public async Task Enroll_ValidRequest_CreatesRegisteredEnrollmentAndSaves()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (period, course, section) = SetupValidRepository(studentId, now);

        var handler = CreateEnrollHandler(now);
        var result = await handler.HandleAsync(studentId, new EnrollCommand(section.Id));

        result.StudentId.Should().Be(studentId);
        result.CourseSectionId.Should().Be(section.Id);
        result.Status.Should().Be(EnrollmentStatus.Registered);
        result.CreatedAt.Should().Be(now);
        _repository.Verify(x => x.AddAsync(It.Is<Enrollment>(e => e.Id == result.Id), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Enroll_PreviouslyCancelledEnrollment_ReRegistersWithoutAddingDuplicateRow()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now);
        var existing = Enrollment.Create(studentId, section.Id, now.AddDays(-1));
        existing.Cancel(now.AddHours(-1));

        _repository.Setup(x => x.GetByStudentAndSectionAsync(studentId, section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var handler = CreateEnrollHandler(now);
        var result = await handler.HandleAsync(studentId, new EnrollCommand(section.Id));

        result.Id.Should().Be(existing.Id);
        result.Status.Should().Be(EnrollmentStatus.Registered);
        _repository.Verify(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Enroll_EmptyStudentId_ThrowsUnauthorizedAccessException()
    {
        var handler = CreateEnrollHandler(DateTime.UtcNow);

        await FluentActions.Invoking(() => handler.HandleAsync(Guid.Empty, new EnrollCommand(Guid.NewGuid())))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Enroll_MissingSection_ThrowsKeyNotFoundException()
    {
        var sectionId = Guid.NewGuid();
        _repository.Setup(x => x.GetSectionAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseSection?)null);

        var handler = CreateEnrollHandler(DateTime.UtcNow);

        await FluentActions.Invoking(() => handler.HandleAsync(Guid.NewGuid(), new EnrollCommand(sectionId)))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Enroll_ClosedPeriod_ThrowsDomainExceptionAndDoesNotSave()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(
            studentId,
            now,
            periodStarts: now.AddDays(-5),
            periodEnds: now.AddDays(-1));

        var handler = CreateEnrollHandler(now);

        await FluentActions.Invoking(() => handler.HandleAsync(studentId, new EnrollCommand(section.Id)))
            .Should().ThrowAsync<DomainException>()
            .WithMessage("*period*");

        _repository.Verify(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enroll_SectionFull_CreatesWaitlistedEnrollmentAndSaves()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now, capacity: 2, registeredCount: 2);

        var handler = CreateEnrollHandler(now);
        var result = await handler.HandleAsync(studentId, new EnrollCommand(section.Id));

        result.Status.Should().Be(EnrollmentStatus.Waitlisted);
        _repository.Verify(x => x.AddAsync(
            It.Is<Enrollment>(e => e.Id == result.Id && e.Status == EnrollmentStatus.Waitlisted),
            It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Enroll_SectionFullWithScheduleConflict_ThrowsDomainExceptionAndDoesNotWaitlist()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now, capacity: 1, registeredCount: 1, hasConflict: true);

        var handler = CreateEnrollHandler(now);

        await FluentActions.Invoking(() => handler.HandleAsync(studentId, new EnrollCommand(section.Id)))
            .Should().ThrowAsync<DomainException>();

        _repository.Verify(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enroll_ScheduleConflict_ThrowsDomainExceptionAndDoesNotSave()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now, hasConflict: true);

        var handler = CreateEnrollHandler(now);

        await FluentActions.Invoking(() => handler.HandleAsync(studentId, new EnrollCommand(section.Id)))
            .Should().ThrowAsync<DomainException>()
            .WithMessage("*conflicts*");

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enroll_PrerequisitesNotMet_ThrowsDomainExceptionAndDoesNotSave()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now, prerequisitesMet: false);

        var handler = CreateEnrollHandler(now);

        await FluentActions.Invoking(() => handler.HandleAsync(studentId, new EnrollCommand(section.Id)))
            .Should().ThrowAsync<DomainException>()
            .WithMessage("*prerequisite*");

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enroll_DuplicateCourseInPeriod_ThrowsDomainExceptionAndDoesNotSave()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var studentId = Guid.NewGuid();
        var (_, _, section) = SetupValidRepository(studentId, now, alreadyRegistered: true);

        var handler = CreateEnrollHandler(now);

        await FluentActions.Invoking(() => handler.HandleAsync(studentId, new EnrollCommand(section.Id)))
            .Should().ThrowAsync<DomainException>()
            .WithMessage("*already registered*");

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_OwnerStudent_MarksCancelledAndSaves()
    {
        var studentId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, Guid.NewGuid(), DateTime.UtcNow);
        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new CancelEnrollmentCommandHandler(_repository.Object);
        await handler.HandleAsync(new CancelEnrollmentCommand(enrollment.Id, studentId, IsAdmin: false));

        enrollment.Status.Should().Be(EnrollmentStatus.Cancelled);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_AdminForAnotherStudent_MarksCancelledAndSaves()
    {
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var enrollment = Enrollment.Create(ownerId, Guid.NewGuid(), DateTime.UtcNow);
        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new CancelEnrollmentCommandHandler(_repository.Object);
        await handler.HandleAsync(new CancelEnrollmentCommand(enrollment.Id, adminId, IsAdmin: true));

        enrollment.Status.Should().Be(EnrollmentStatus.Cancelled);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_DifferentStudent_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var enrollment = Enrollment.Create(ownerId, Guid.NewGuid(), DateTime.UtcNow);
        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new CancelEnrollmentCommandHandler(_repository.Object);

        await FluentActions.Invoking(() =>
                handler.HandleAsync(new CancelEnrollmentCommand(enrollment.Id, otherStudentId, IsAdmin: false)))
            .Should().ThrowAsync<ForbiddenException>();

        enrollment.Status.Should().Be(EnrollmentStatus.Registered);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_NotFound_ThrowsKeyNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Enrollment?)null);

        var handler = new CancelEnrollmentCommandHandler(_repository.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new CancelEnrollmentCommand(id, Guid.NewGuid(), IsAdmin: false)))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Queries_ReturnMappedEnrollmentDtos()
    {
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, sectionId, DateTime.UtcNow);

        _repository.Setup(x => x.GetByStudentAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([enrollment]);
        _repository.Setup(x => x.GetBySectionAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([enrollment]);

        var myResult = await new GetMyEnrollmentsQueryHandler(_repository.Object).HandleAsync(studentId);
        var sectionResult = await new GetSectionEnrollmentsQueryHandler(_repository.Object).HandleAsync(sectionId);

        myResult.Should().ContainSingle(x => x.Id == enrollment.Id && x.CourseSectionId == sectionId);
        sectionResult.Should().ContainSingle(x => x.Id == enrollment.Id && x.StudentId == studentId);
    }

    private EnrollCommandHandler CreateEnrollHandler(DateTime now)
        => new(_repository.Object, _rules, new FixedTimeProvider(now));

    private (RegistrationPeriod Period, Course Course, CourseSection Section) SetupValidRepository(
        Guid studentId,
        DateTime now,
        DateTime? periodStarts = null,
        DateTime? periodEnds = null,
        int capacity = 30,
        int registeredCount = 0,
        bool hasConflict = false,
        bool prerequisitesMet = true,
        bool alreadyRegistered = false)
    {
        var period = RegistrationPeriod.Create(
            "HK1-2026",
            periodStarts ?? now.AddDays(-1),
            periodEnds ?? now.AddDays(1));
        var course = Course.Create("CS101", "Programming", 3);
        var section = CourseSection.Create(course.Id, period.Id, "CS101-01", "Dr. Tran", capacity);

        _repository.Setup(x => x.GetSectionAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _repository.Setup(x => x.GetPeriodAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
        _repository.Setup(x => x.GetCourseAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _repository.Setup(x => x.CountRegisteredAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(registeredCount);
        _repository.Setup(x => x.HasScheduleConflictAsync(studentId, section.Id, period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(hasConflict);
        _repository.Setup(x => x.ArePrerequisitesMetAsync(studentId, course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(prerequisitesMet);
        _repository.Setup(x => x.IsAlreadyRegisteredForCourseAsync(studentId, course.Id, period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(alreadyRegistered);
        _repository.Setup(x => x.GetByStudentAndSectionAsync(studentId, section.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Enrollment?)null);

        return (period, course, section);
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
    }
}
