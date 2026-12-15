using CourseReg.Domain.Events;
using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class Enrollment
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid CourseSectionId { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Enrollment() { }

    public static Enrollment Create(
        Guid studentId,
        Guid sectionId,
        DateTime now,
        EnrollmentStatus status = EnrollmentStatus.Registered)
    {
        if (studentId == Guid.Empty)
            throw new DomainException("Student id is required.");
        if (sectionId == Guid.Empty)
            throw new DomainException("Course section id is required.");
        if (status == EnrollmentStatus.Cancelled)
            throw new DomainException("New enrollment cannot start as cancelled.");

        return new Enrollment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            CourseSectionId = sectionId,
            Status = status,
            CreatedAt = now
        };
    }

    public void Cancel(DateTime now)
    {
        if (Status == EnrollmentStatus.Cancelled)
            throw new DomainException("Enrollment is already cancelled.");

        var previousStatus = Status;
        Status = EnrollmentStatus.Cancelled;
        _domainEvents.Add(new EnrollmentCancelledEvent(Id, CourseSectionId, previousStatus, now));
    }

    public void ReRegister(DateTime now, EnrollmentStatus status = EnrollmentStatus.Registered)
    {
        if (Status != EnrollmentStatus.Cancelled)
            throw new DomainException("Only cancelled enrollments can be re-registered.");
        if (status == EnrollmentStatus.Cancelled)
            throw new DomainException("Re-registered enrollment cannot be cancelled.");

        Status = status;
        CreatedAt = now;
    }

    public void PromoteFromWaitlist()
    {
        if (Status != EnrollmentStatus.Waitlisted)
            throw new DomainException("Only waitlisted enrollments can be promoted.");

        Status = EnrollmentStatus.Registered;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
