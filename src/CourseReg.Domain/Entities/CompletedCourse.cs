using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class CompletedCourse
{
    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid CourseId { get; private set; }
    public decimal Score { get; private set; }

    private CompletedCourse() { }

    public static CompletedCourse Create(Guid studentId, Guid courseId, decimal score)
    {
        if (studentId == Guid.Empty)
            throw new DomainException("Student id is required.");
        if (courseId == Guid.Empty)
            throw new DomainException("Course id is required.");
        if (score is < 0 or > 10)
            throw new DomainException("Score must be between 0 and 10.");

        return new CompletedCourse
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            CourseId = courseId,
            Score = score
        };
    }
}
