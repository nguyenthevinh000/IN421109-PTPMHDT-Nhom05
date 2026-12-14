using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Entities;

public class ScheduleSlot
{
    public DayOfWeek DayOfWeek { get; private set; }
    public int StartPeriod { get; private set; }
    public int EndPeriod { get; private set; }
    public string Room { get; private set; } = string.Empty;

    private ScheduleSlot() { }

    public static ScheduleSlot Create(DayOfWeek day, int startPeriod, int endPeriod, string room)
    {
        if (startPeriod is < 1 or > 15 || endPeriod is < 1 or > 15)
            throw new DomainException("Schedule periods must be between 1 and 15.");
        if (startPeriod > endPeriod)
            throw new DomainException("Start period cannot be greater than end period.");
        if (string.IsNullOrWhiteSpace(room))
            throw new DomainException("Room is required.");

        return new ScheduleSlot
        {
            DayOfWeek = day,
            StartPeriod = startPeriod,
            EndPeriod = endPeriod,
            Room = room.Trim()
        };
    }
}
