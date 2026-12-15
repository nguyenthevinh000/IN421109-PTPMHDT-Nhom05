using CourseReg.Application.Stats;
using CourseReg.Domain.Entities;
using CourseReg.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Stats;

public class EnrollmentStatsStore(CourseRegDbContext db) : IEnrollmentStatsStore
{
    public async Task<IReadOnlyList<SectionEnrollmentStatDto>> GetSectionStatsAsync(
        Guid? periodId,
        CancellationToken ct = default)
    {
        var sectionsQuery = db.CourseSections.AsNoTracking();
        if (periodId.HasValue)
            sectionsQuery = sectionsQuery.Where(s => s.RegistrationPeriodId == periodId.Value);

        var sections = await (
            from s in sectionsQuery
            join c in db.Courses.AsNoTracking() on s.CourseId equals c.Id
            select new
            {
                s.Id,
                s.Code,
                CourseCode = c.Code,
                CourseName = c.Name,
                s.Lecturer,
                s.Capacity
            }).ToListAsync(ct);

        if (sections.Count == 0)
            return [];

        var sectionIds = sections.Select(s => s.Id).ToList();
        var counts = await db.Enrollments.AsNoTracking()
            .Where(e => sectionIds.Contains(e.CourseSectionId) && e.Status != EnrollmentStatus.Cancelled)
            .GroupBy(e => new { e.CourseSectionId, e.Status })
            .Select(g => new { g.Key.CourseSectionId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        var countMap = counts.ToDictionary(x => (x.CourseSectionId, x.Status), x => x.Count);

        return sections
            .Select(s =>
            {
                var registered = countMap.GetValueOrDefault((s.Id, EnrollmentStatus.Registered));
                var waitlisted = countMap.GetValueOrDefault((s.Id, EnrollmentStatus.Waitlisted));
                var fillRate = s.Capacity > 0 ? Math.Round(registered * 100.0 / s.Capacity, 2) : 0;

                return new SectionEnrollmentStatDto(
                    s.Id,
                    s.Code,
                    s.CourseCode,
                    s.CourseName,
                    s.Lecturer,
                    s.Capacity,
                    registered,
                    waitlisted,
                    fillRate);
            })
            .OrderByDescending(x => x.FillRatePercent)
            .ThenBy(x => x.SectionCode)
            .ToList();
    }

    public async Task<IReadOnlyList<CourseEnrollmentStatDto>> GetCourseStatsAsync(
        Guid? periodId,
        CancellationToken ct = default)
    {
        var sectionsQuery = db.CourseSections.AsNoTracking();
        if (periodId.HasValue)
            sectionsQuery = sectionsQuery.Where(s => s.RegistrationPeriodId == periodId.Value);

        var sectionRows = await (
            from s in sectionsQuery
            join c in db.Courses.AsNoTracking() on s.CourseId equals c.Id
            select new
            {
                SectionId = s.Id,
                s.Capacity,
                CourseId = c.Id,
                CourseCode = c.Code,
                CourseName = c.Name,
                c.Credits
            }).ToListAsync(ct);

        if (sectionRows.Count == 0)
            return [];

        var sectionIds = sectionRows.Select(s => s.SectionId).ToList();
        var counts = await db.Enrollments.AsNoTracking()
            .Where(e => sectionIds.Contains(e.CourseSectionId) && e.Status != EnrollmentStatus.Cancelled)
            .GroupBy(e => new { e.CourseSectionId, e.Status })
            .Select(g => new { g.Key.CourseSectionId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        var countMap = counts.ToDictionary(x => (x.CourseSectionId, x.Status), x => x.Count);

        return sectionRows
            .GroupBy(x => new { x.CourseId, x.CourseCode, x.CourseName, x.Credits })
            .Select(g =>
            {
                var totalCapacity = g.Sum(x => x.Capacity);
                var totalRegistered = g.Sum(x => countMap.GetValueOrDefault((x.SectionId, EnrollmentStatus.Registered)));
                var totalWaitlisted = g.Sum(x => countMap.GetValueOrDefault((x.SectionId, EnrollmentStatus.Waitlisted)));
                var fillRate = totalCapacity > 0 ? Math.Round(totalRegistered * 100.0 / totalCapacity, 2) : 0;

                return new CourseEnrollmentStatDto(
                    g.Key.CourseId,
                    g.Key.CourseCode,
                    g.Key.CourseName,
                    g.Key.Credits,
                    g.Count(),
                    totalCapacity,
                    totalRegistered,
                    totalWaitlisted,
                    fillRate);
            })
            .OrderByDescending(x => x.TotalRegistered)
            .ThenBy(x => x.CourseCode)
            .ToList();
    }
}
