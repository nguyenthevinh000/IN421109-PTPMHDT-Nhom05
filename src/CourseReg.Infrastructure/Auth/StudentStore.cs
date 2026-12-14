using CourseReg.Application.Common;
using CourseReg.Application.Students;
using CourseReg.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Auth;

public class StudentStore(CourseRegDbContext db) : IStudentStore
{
    public async Task<PagedResult<StudentDto>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        CancellationToken ct = default)
    {
        var query = StudentQuery();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(u =>
                (u.StudentCode != null && u.StudentCode.ToLower().Contains(term)) ||
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.StudentCode)
            .ThenBy(u => u.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new StudentDto(u.Id, u.Email ?? string.Empty, u.FullName, u.StudentCode ?? string.Empty))
            .ToListAsync(ct);

        return new PagedResult<StudentDto>(items, page, pageSize, totalCount);
    }

    public Task<StudentDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => StudentQuery()
            .Where(u => u.Id == id)
            .Select(u => new StudentDto(u.Id, u.Email ?? string.Empty, u.FullName, u.StudentCode ?? string.Empty))
            .SingleOrDefaultAsync(ct);

    private IQueryable<AppUser> StudentQuery()
        => from u in db.Users.AsNoTracking()
           join ur in db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
           join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
           where r.Name == AppRoles.Student
           select u;
}
