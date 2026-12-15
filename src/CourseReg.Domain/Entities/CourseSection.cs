using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class CourseSection
{
    private readonly List<ScheduleSlot> _slots = [];

    public Guid Id { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid RegistrationPeriodId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Lecturer { get; private set; } = string.Empty;
    public int Capacity { get; private set; }
    public IReadOnlyCollection<ScheduleSlot> Slots => _slots.AsReadOnly();

    private CourseSection() { }

    public static CourseSection Create(
        Guid courseId,
        Guid periodId,
        string code,
        string lecturer,
        int capacity)
    {
        Validate(courseId, periodId, code, lecturer, capacity);

        return new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            RegistrationPeriodId = periodId,
            Code = code.Trim().ToUpperInvariant(),
            Lecturer = lecturer.Trim(),
            Capacity = capacity
        };
    }

    public void Update(Guid courseId, Guid periodId, string code, string lecturer, int capacity)
    {
        Validate(courseId, periodId, code, lecturer, capacity);
        CourseId = courseId;
        RegistrationPeriodId = periodId;
        Code = code.Trim().ToUpperInvariant();
        Lecturer = lecturer.Trim();
        Capacity = capacity;
    }

    public void SetScheduleSlot(ScheduleSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        _slots.Clear();
        _slots.Add(slot);
    }

    private static void Validate(Guid courseId, Guid periodId, string code, string lecturer, int capacity)
    {
        if (courseId == Guid.Empty)
            throw new DomainException("Course id is required.");
        if (periodId == Guid.Empty)
            throw new DomainException("Registration period id is required.");
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Section code is required.");
        if (string.IsNullOrWhiteSpace(lecturer))
            throw new DomainException("Lecturer name is required.");
        if (capacity <= 0)
            throw new DomainException("Section capacity must be greater than zero.");
    }

    public void AddSlot(ScheduleSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        _slots.Add(slot);
    }
}
