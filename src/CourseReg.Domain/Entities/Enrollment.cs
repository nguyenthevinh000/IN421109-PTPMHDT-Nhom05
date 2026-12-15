using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class Enrollment
{
    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid CourseSectionId { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Enrollment() { }

    public static Enrollment Create(Guid studentId, Guid sectionId, DateTime now)
    {
        if (studentId == Guid.Empty)
            throw new DomainException("Student id is required.");
        if (sectionId == Guid.Empty)
            throw new DomainException("Course section id is required.");

        return new Enrollment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            CourseSectionId = sectionId,
            Status = EnrollmentStatus.Registered,
            CreatedAt = now
        };
    }

    public void Cancel(DateTime now)
    {
        if (Status == EnrollmentStatus.Cancelled)
            throw new DomainException("Enrollment is already cancelled.");

        Status = EnrollmentStatus.Cancelled;
    }

    public void ReRegister(DateTime now)
    {
        if (Status != EnrollmentStatus.Cancelled)
            throw new DomainException("Only cancelled enrollments can be re-registered.");

        Status = EnrollmentStatus.Registered;
        CreatedAt = now;
    }
}
