using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class Course
{
    private readonly List<CoursePrerequisite> _prerequisites = [];

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int Credits { get; private set; }
    public IReadOnlyCollection<CoursePrerequisite> Prerequisites => _prerequisites.AsReadOnly();

    private Course() { }

    public static Course Create(string code, string name, int credits)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Course code is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Course name is required.");
        if (credits is < 1 or > 10)
            throw new DomainException("Course credits must be between 1 and 10.");

        return new Course
        {
            Id = Guid.NewGuid(),
            Code = NormalizeCode(code),
            Name = name.Trim(),
            Credits = credits
        };
    }

    public void Update(string code, string name, int credits)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Course code is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Course name is required.");
        if (credits is < 1 or > 10)
            throw new DomainException("Course credits must be between 1 and 10.");

        Code = NormalizeCode(code);
        Name = name.Trim();
        Credits = credits;
    }

    public static string NormalizeCode(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    public void AddPrerequisite(Guid prerequisiteCourseId)
    {
        if (prerequisiteCourseId == Guid.Empty)
            throw new DomainException("Prerequisite course id is required.");
        if (prerequisiteCourseId == Id)
            throw new DomainException("A course cannot be its own prerequisite.");
        if (_prerequisites.Any(p => p.PrerequisiteCourseId == prerequisiteCourseId))
            throw new DomainException("Prerequisite already exists for this course.");

        _prerequisites.Add(new CoursePrerequisite(Id, prerequisiteCourseId));
    }
}
