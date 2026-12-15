using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Events;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Enrollments;

public class WaitlistServiceTests
{
    private readonly Mock<IEnrollmentRepository> _repository = new();

    [Fact]
    public async Task HandleAsync_RegisteredCancelledWithSpotAndWaitlisted_PromotesEarliestAndSaves()
    {
        var courseId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var section = CourseSection.Create(courseId, periodId, "CS101-01", "Dr. Le", 2);
        var waitlisted = Enrollment.Create(Guid.NewGuid(), section.Id, DateTime.UtcNow.AddMinutes(-10), EnrollmentStatus.Waitlisted);

        _repository.Setup(x => x.GetSectionAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _repository.Setup(x => x.CountRegisteredAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _repository.Setup(x => x.GetEarliestWaitlistedAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(waitlisted);

        var service = new WaitlistService(_repository.Object);
        await service.HandleAsync(new EnrollmentCancelledEvent(Guid.NewGuid(), section.Id, EnrollmentStatus.Registered, DateTime.UtcNow));

        waitlisted.Status.Should().Be(EnrollmentStatus.Registered);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WaitlistedCancelled_DoesNotPromoteAnyone()
    {
        var sectionId = Guid.NewGuid();
        var service = new WaitlistService(_repository.Object);

        await service.HandleAsync(new EnrollmentCancelledEvent(Guid.NewGuid(), sectionId, EnrollmentStatus.Waitlisted, DateTime.UtcNow));

        _repository.Verify(x => x.GetEarliestWaitlistedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_NoWaitlistedStudents_DoesNotSave()
    {
        var section = CourseSection.Create(Guid.NewGuid(), Guid.NewGuid(), "CS101-01", "Dr. Le", 2);
        _repository.Setup(x => x.GetSectionAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _repository.Setup(x => x.CountRegisteredAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _repository.Setup(x => x.GetEarliestWaitlistedAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Enrollment?)null);

        var service = new WaitlistService(_repository.Object);
        await service.HandleAsync(new EnrollmentCancelledEvent(Guid.NewGuid(), section.Id, EnrollmentStatus.Registered, DateTime.UtcNow));

        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_SectionStillAtCapacity_DoesNotPromote()
    {
        var section = CourseSection.Create(Guid.NewGuid(), Guid.NewGuid(), "CS101-01", "Dr. Le", 1);
        _repository.Setup(x => x.GetSectionAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _repository.Setup(x => x.CountRegisteredAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new WaitlistService(_repository.Object);
        await service.HandleAsync(new EnrollmentCancelledEvent(Guid.NewGuid(), section.Id, EnrollmentStatus.Registered, DateTime.UtcNow));

        _repository.Verify(x => x.GetEarliestWaitlistedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelHandler_WithDispatcher_DispatchesEnrollmentCancelledEvent()
    {
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, sectionId, DateTime.UtcNow);
        var dispatcher = new Mock<IDomainEventDispatcher>();

        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);

        var handler = new CancelEnrollmentCommandHandler(_repository.Object, dispatcher.Object);
        await handler.HandleAsync(new CancelEnrollmentCommand(enrollment.Id, studentId, IsAdmin: false));

        dispatcher.Verify(x => x.DispatchAsync(
            It.Is<EnrollmentCancelledEvent>(e =>
                e.EnrollmentId == enrollment.Id
                && e.CourseSectionId == sectionId
                && e.PreviousStatus == EnrollmentStatus.Registered),
            It.IsAny<CancellationToken>()), Times.Once);
        enrollment.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void PromoteFromWaitlist_WhenAlreadyRegistered_ThrowsDomainException()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, EnrollmentStatus.Registered);

        FluentActions.Invoking(() => enrollment.PromoteFromWaitlist())
            .Should().Throw<DomainException>();
    }
}
