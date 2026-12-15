using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Repositories;

public interface ICourseRepository
{
    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<Course?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByCodeAsync(string code, Guid? excludingCourseId = null, CancellationToken ct = default);
    Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Course course, CancellationToken ct = default);
    void Remove(Course course);
    Task SaveChangesAsync(CancellationToken ct = default);
}
