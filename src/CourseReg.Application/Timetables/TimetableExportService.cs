using System.Globalization;
using System.Text;
using CourseReg.Domain.Exceptions;

namespace CourseReg.Application.Timetables;

public record TimetableScheduleSlot(DayOfWeek DayOfWeek, int StartPeriod, int EndPeriod, string Room);

public record TimetableSection(
    Guid EnrollmentId,
    string CourseCode,
    string CourseName,
    string SectionCode,
    IReadOnlyList<TimetableScheduleSlot> Slots);

public record TimetablePeriodData(
    Guid Id,
    string Name,
    DateTime StartsAt,
    DateTime EndsAt,
    IReadOnlyList<TimetableSection> Sections);

public interface ITimetableExportRepository
{
    Task<TimetablePeriodData?> GetRegisteredTimetableAsync(
        Guid studentId,
        Guid periodId,
        CancellationToken ct = default);
}

public class TimetableExportService(ITimetableExportRepository repository)
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TimeOnly[] PeriodStarts =
    [
        new(7, 0), new(7, 50), new(8, 50), new(9, 40), new(10, 40), new(11, 30),
        new(13, 0), new(13, 50), new(14, 40), new(15, 40), new(16, 30)
    ];
    private static readonly TimeOnly[] PeriodEnds =
    [
        new(7, 50), new(8, 40), new(9, 40), new(10, 30), new(11, 30), new(12, 20),
        new(13, 50), new(14, 40), new(15, 30), new(16, 30), new(17, 20)
    ];

    public async Task<string> GenerateAsync(Guid studentId, Guid periodId, CancellationToken ct = default)
    {
        var period = await repository.GetRegisteredTimetableAsync(studentId, periodId, ct)
            ?? throw new KeyNotFoundException($"Registration period '{periodId}' was not found.");

        var calendar = new StringBuilder();
        AppendLine(calendar, "BEGIN:VCALENDAR");
        AppendLine(calendar, "VERSION:2.0");
        AppendLine(calendar, "PRODID:-//CourseReg//Personal Timetable//EN");
        AppendLine(calendar, "CALSCALE:GREGORIAN");
        AppendLine(calendar, "METHOD:PUBLISH");
        AppendLine(calendar, $"X-WR-CALNAME:{EscapeText(period.Name)}");

        var periodStartDate = LocalDate(period.StartsAt);
        var periodEndDate = LocalDate(period.EndsAt);
        var until = ToUtc(periodEndDate.ToDateTime(new TimeOnly(23, 59, 59)));
        var stamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

        foreach (var section in period.Sections.OrderBy(item => item.CourseCode).ThenBy(item => item.SectionCode))
        {
            for (var index = 0; index < section.Slots.Count; index++)
            {
                var slot = section.Slots[index];
                var date = FirstOccurrence(periodStartDate, slot.DayOfWeek);
                if (date > periodEndDate)
                    continue;

                var (startTime, endTime) = PeriodTimes(slot.StartPeriod, slot.EndPeriod);
                var start = ToUtc(date.ToDateTime(startTime));
                var end = ToUtc(date.ToDateTime(endTime));

                AppendLine(calendar, "BEGIN:VEVENT");
                AppendLine(calendar, $"UID:{section.EnrollmentId:N}-{index}@coursereg");
                AppendLine(calendar, $"DTSTAMP:{stamp}");
                AppendLine(calendar, $"DTSTART:{FormatDateTime(start)}");
                AppendLine(calendar, $"DTEND:{FormatDateTime(end)}");
                AppendLine(calendar, $"RRULE:FREQ=WEEKLY;UNTIL={FormatDateTime(until)}");
                AppendLine(calendar, $"SUMMARY:{EscapeText($"{section.CourseCode} - {section.CourseName} ({section.SectionCode})")}");
                AppendLine(calendar, $"LOCATION:{EscapeText(slot.Room)}");
                AppendLine(calendar, $"DESCRIPTION:{EscapeText($"Class periods {slot.StartPeriod}-{slot.EndPeriod}")}");
                AppendLine(calendar, "END:VEVENT");
            }
        }

        AppendLine(calendar, "END:VCALENDAR");
        return calendar.ToString();
    }

    private static DateOnly LocalDate(DateTime utcDateTime)
        => DateOnly.FromDateTime(new DateTimeOffset(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc))
            .ToOffset(VietnamOffset).DateTime);

    private static DateOnly FirstOccurrence(DateOnly from, DayOfWeek day)
    {
        var daysUntil = ((int)day - (int)from.DayOfWeek + 7) % 7;
        return from.AddDays(daysUntil);
    }

    private static (TimeOnly Start, TimeOnly End) PeriodTimes(int startPeriod, int endPeriod)
    {
        if (startPeriod == 12 && endPeriod == 14)
            return (new TimeOnly(17, 30), new TimeOnly(20, 0));
        if (startPeriod is < 1 or > 11 || endPeriod is < 1 or > 11)
            throw new DomainException("Only the combined 12-14 evening block is supported after period 11.");

        return (PeriodStarts[startPeriod - 1], PeriodEnds[endPeriod - 1]);
    }

    private static DateTimeOffset ToUtc(DateTime localDateTime)
        => new DateTimeOffset(localDateTime, VietnamOffset).ToUniversalTime();

    private static string FormatDateTime(DateTimeOffset value)
        => value.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string EscapeText(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal);

    private static void AppendLine(StringBuilder output, string line)
    {
        var current = new StringBuilder();
        var byteCount = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            if (byteCount + rune.Utf8SequenceLength > 75)
            {
                output.Append(current).Append("\r\n ");
                current.Clear();
                byteCount = 1;
            }

            current.Append(rune.ToString());
            byteCount += rune.Utf8SequenceLength;
        }

        output.Append(current).Append("\r\n");
    }
}
