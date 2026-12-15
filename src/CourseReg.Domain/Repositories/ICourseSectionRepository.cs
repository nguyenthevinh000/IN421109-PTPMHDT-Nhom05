using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Repositories;

public interface ICourseSectionRepository
{
    Task<(IReadOnlyList<CourseSection> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? periodId,
        Guid? courseId,
        CancellationToken ct = default);

    Task<CourseSection?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> CourseExistsAsync(Guid courseId, CancellationToken ct = default);
    Task<bool> RegistrationPeriodExistsAsync(Guid periodId, CancellationToken ct = default);
    Task<bool> ExistsByCodeAsync(string code, Guid? excludingSectionId = null, CancellationToken ct = default);
    Task<bool> HasEnrollmentsAsync(Guid sectionId, CancellationToken ct = default);
    Task AddAsync(CourseSection section, CancellationToken ct = default);
    void Remove(CourseSection section);
    Task SaveChangesAsync(CancellationToken ct = default);
}
