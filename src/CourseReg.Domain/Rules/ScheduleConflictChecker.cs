using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Rules;

public static class ScheduleConflictChecker
{
    public static bool SlotsOverlap(ScheduleSlot first, ScheduleSlot second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        return first.DayOfWeek == second.DayOfWeek
            && first.StartPeriod <= second.EndPeriod
            && second.StartPeriod <= first.EndPeriod;
    }

    public static bool HasConflict(CourseSection targetSection, IEnumerable<CourseSection> existingSections)
    {
        ArgumentNullException.ThrowIfNull(targetSection);
        ArgumentNullException.ThrowIfNull(existingSections);

        return existingSections.Any(existing =>
            targetSection.Slots.Any(targetSlot =>
                existing.Slots.Any(existingSlot => SlotsOverlap(targetSlot, existingSlot))));
    }
}
