using CourseReg.Application.Timetables;
using CourseReg.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Persistence;

public class TimetableExportRepository(CourseRegDbContext db) : ITimetableExportRepository
{
    public async Task<TimetablePeriodData?> GetRegisteredTimetableAsync(
        Guid studentId,
        Guid periodId,
        CancellationToken ct = default)
    {
        var period = await db.RegistrationPeriods.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == periodId, ct);
        if (period is null)
            return null;

        var registrations = await (
                from enrollment in db.Enrollments.AsNoTracking()
                join section in db.CourseSections.AsNoTracking()
                    on enrollment.CourseSectionId equals section.Id
                where enrollment.StudentId == studentId
                    && enrollment.Status == EnrollmentStatus.Registered
                    && section.RegistrationPeriodId == periodId
                select new { enrollment.Id, SectionId = section.Id, section.CourseId })
            .ToListAsync(ct);

        var sectionIds = registrations.Select(item => item.SectionId).Distinct().ToArray();
        var sections = await db.CourseSections.AsNoTracking()
            .Include(section => section.Slots)
            .Where(section => sectionIds.Contains(section.Id))
            .ToDictionaryAsync(section => section.Id, ct);
        var courseIds = registrations.Select(item => item.CourseId).Distinct().ToArray();
        var courses = await db.Courses.AsNoTracking()
            .Where(course => courseIds.Contains(course.Id))
            .ToDictionaryAsync(course => course.Id, ct);

        var timetableSections = registrations
            .Select(registration =>
            {
                var section = sections[registration.SectionId];
                var course = courses[registration.CourseId];
                return new TimetableSection(
                    registration.Id,
                    course.Code,
                    course.Name,
                    section.Code,
                    section.Slots.Select(slot => new TimetableScheduleSlot(
                        slot.DayOfWeek,
                        slot.StartPeriod,
                        slot.EndPeriod,
                        slot.Room)).ToArray());
            })
            .ToArray();

        return new TimetablePeriodData(
            period.Id,
            period.Name,
            period.StartsAt,
            period.EndsAt,
            timetableSections);
    }
}
