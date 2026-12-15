using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class RegistrationPeriod
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }

    private RegistrationPeriod() { }

    public static RegistrationPeriod Create(string name, DateTime startsAt, DateTime endsAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Registration period name is required.");
        if (endsAt <= startsAt)
            throw new DomainException("Registration period end time must be after start time.");

        return new RegistrationPeriod
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            StartsAt = startsAt,
            EndsAt = endsAt
        };
    }

    public void Update(string name, DateTime startsAt, DateTime endsAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Registration period name is required.");
        if (endsAt <= startsAt)
            throw new DomainException("Registration period end time must be after start time.");

        Name = name.Trim();
        StartsAt = startsAt;
        EndsAt = endsAt;
    }
}
