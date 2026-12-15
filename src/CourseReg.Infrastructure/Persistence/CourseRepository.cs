using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Persistence;

public class CourseRepository(CourseRegDbContext db) : ICourseRepository
{
    public async Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Courses.AsNoTracking().Include(course => course.Prerequisites);
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(course => course.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public Task<Course?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.Courses.Include(course => course.Prerequisites)
            .SingleOrDefaultAsync(course => course.Id == id, ct);

    public Task<bool> ExistsByCodeAsync(string code, Guid? excludingCourseId = null, CancellationToken ct = default)
        => db.Courses.AnyAsync(course =>
            course.Code == code && (!excludingCourseId.HasValue || course.Id != excludingCourseId.Value), ct);

    public Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct = default)
        => db.Courses.AnyAsync(course => course.Id == id, ct);

    public async Task AddAsync(Course course, CancellationToken ct = default)
    {
        await db.Courses.AddAsync(course, ct);
    }

    public void Remove(Course course) => db.Courses.Remove(course);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
