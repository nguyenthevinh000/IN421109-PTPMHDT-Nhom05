using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Persistence;

public class CourseSectionRepository(CourseRegDbContext db) : ICourseSectionRepository
{
    public async Task<(IReadOnlyList<CourseSection> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? periodId,
        Guid? courseId,
        CancellationToken ct = default)
    {
        var query = db.CourseSections.AsNoTracking().Include(section => section.Slots).AsQueryable();
        if (periodId.HasValue)
            query = query.Where(section => section.RegistrationPeriodId == periodId.Value);
        if (courseId.HasValue)
            query = query.Where(section => section.CourseId == courseId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(section => section.RegistrationPeriodId)
            .ThenBy(section => section.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public Task<CourseSection?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.CourseSections.Include(section => section.Slots)
            .SingleOrDefaultAsync(section => section.Id == id, ct);

    public Task<bool> CourseExistsAsync(Guid courseId, CancellationToken ct = default)
        => db.Courses.AnyAsync(course => course.Id == courseId, ct);

    public Task<bool> RegistrationPeriodExistsAsync(Guid periodId, CancellationToken ct = default)
        => db.RegistrationPeriods.AnyAsync(period => period.Id == periodId, ct);

    public Task<bool> ExistsByCodeAsync(
        string code,
        Guid? excludingSectionId = null,
        CancellationToken ct = default)
        => db.CourseSections.AnyAsync(section =>
            section.Code == code && (!excludingSectionId.HasValue || section.Id != excludingSectionId.Value), ct);

    public Task<bool> HasEnrollmentsAsync(Guid sectionId, CancellationToken ct = default)
        => db.Enrollments.AnyAsync(enrollment => enrollment.CourseSectionId == sectionId, ct);

    public async Task AddAsync(CourseSection section, CancellationToken ct = default)
    {
        await db.CourseSections.AddAsync(section, ct);
    }

    public void Remove(CourseSection section) => db.CourseSections.Remove(section);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
