using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Repositories;

public interface IEnrollmentRepository
{
    Task<CourseSection?> GetSectionAsync(Guid sectionId, CancellationToken ct = default);
    Task<RegistrationPeriod?> GetPeriodAsync(Guid periodId, CancellationToken ct = default);
    Task<Course?> GetCourseAsync(Guid courseId, CancellationToken ct = default);
    Task<int> CountRegisteredAsync(Guid sectionId, CancellationToken ct = default);
    Task<bool> HasScheduleConflictAsync(Guid studentId, Guid sectionId, Guid periodId, CancellationToken ct = default);
    Task<bool> ArePrerequisitesMetAsync(Guid studentId, Guid courseId, CancellationToken ct = default);
    Task<bool> IsAlreadyRegisteredForCourseAsync(Guid studentId, Guid courseId, Guid periodId, CancellationToken ct = default);
    Task<Enrollment?> GetByIdAsync(Guid enrollmentId, CancellationToken ct = default);
    Task<Enrollment?> GetByStudentAndSectionAsync(Guid studentId, Guid sectionId, CancellationToken ct = default);
    Task<Enrollment?> GetEarliestWaitlistedAsync(Guid sectionId, CancellationToken ct = default);
    Task<IReadOnlyList<Enrollment>> GetByStudentAsync(Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<Enrollment>> GetBySectionAsync(Guid sectionId, CancellationToken ct = default);
    Task AddAsync(Enrollment enrollment, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
