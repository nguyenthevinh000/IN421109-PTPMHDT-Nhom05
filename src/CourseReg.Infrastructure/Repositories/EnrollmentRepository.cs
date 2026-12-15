using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using CourseReg.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Repositories;

public class EnrollmentRepository(CourseRegDbContext dbContext) : IEnrollmentRepository
{
    public Task<CourseSection?> GetSectionAsync(Guid sectionId, CancellationToken ct = default)
        => dbContext.CourseSections.Include(x => x.Slots).FirstOrDefaultAsync(x => x.Id == sectionId, ct);

    public Task<RegistrationPeriod?> GetPeriodAsync(Guid periodId, CancellationToken ct = default)
        => dbContext.RegistrationPeriods.FirstOrDefaultAsync(x => x.Id == periodId, ct);

    public Task<Course?> GetCourseAsync(Guid courseId, CancellationToken ct = default)
        => dbContext.Courses.Include(x => x.Prerequisites).FirstOrDefaultAsync(x => x.Id == courseId, ct);

    public Task<int> CountRegisteredAsync(Guid sectionId, CancellationToken ct = default)
        => dbContext.Enrollments.CountAsync(x =>
            x.CourseSectionId == sectionId && x.Status == EnrollmentStatus.Registered, ct);

    public async Task<bool> HasScheduleConflictAsync(Guid studentId, Guid sectionId, Guid periodId, CancellationToken ct = default)
    {
        var target = await dbContext.CourseSections
            .Include(x => x.Slots)
            .FirstOrDefaultAsync(x => x.Id == sectionId, ct);
        if (target is null)
            return false;

        var enrolledSectionIds = await dbContext.Enrollments
            .Where(x => x.StudentId == studentId
                && x.Status == EnrollmentStatus.Registered)
            .Join(dbContext.CourseSections.Where(x => x.RegistrationPeriodId == periodId),
                x => x.CourseSectionId,
                x => x.Id,
                (enrollment, section) => section.Id)
            .ToListAsync(ct);

        if (enrolledSectionIds.Count == 0)
            return false;

        var existingSections = await dbContext.CourseSections
            .Include(x => x.Slots)
            .Where(x => enrolledSectionIds.Contains(x.Id))
            .ToListAsync(ct);

        return existingSections.Any(existing =>
            target.Slots.Any(targetSlot =>
                existing.Slots.Any(existingSlot =>
                    targetSlot.DayOfWeek == existingSlot.DayOfWeek
                    && targetSlot.StartPeriod <= existingSlot.EndPeriod
                    && existingSlot.StartPeriod <= targetSlot.EndPeriod)));
    }

    public async Task<bool> ArePrerequisitesMetAsync(Guid studentId, Guid courseId, CancellationToken ct = default)
    {
        var prerequisites = await dbContext.Courses
            .Where(x => x.Id == courseId)
            .SelectMany(x => x.Prerequisites)
            .Select(x => x.PrerequisiteCourseId)
            .ToListAsync(ct);

        if (prerequisites.Count == 0)
            return true;

        var passingCourseIds = await dbContext.CompletedCourses
            .Where(x => x.StudentId == studentId
                && x.Score >= 4.0m
                && prerequisites.Contains(x.CourseId))
            .Select(x => x.CourseId)
            .Distinct()
            .ToListAsync(ct);

        return prerequisites.All(passingCourseIds.Contains);
    }

    public Task<bool> IsAlreadyRegisteredForCourseAsync(Guid studentId, Guid courseId, Guid periodId, CancellationToken ct = default)
        => dbContext.Enrollments
            .Where(x => x.StudentId == studentId
                && x.Status == EnrollmentStatus.Registered
                && x.CourseSectionId != Guid.Empty)
            .Join(dbContext.CourseSections.Where(x => x.CourseId == courseId && x.RegistrationPeriodId == periodId),
                x => x.CourseSectionId,
                x => x.Id,
                (enrollment, section) => enrollment.Id)
            .AnyAsync(ct);

    public Task<Enrollment?> GetByIdAsync(Guid enrollmentId, CancellationToken ct = default)
        => dbContext.Enrollments.FirstOrDefaultAsync(x => x.Id == enrollmentId, ct);

    public async Task<IReadOnlyList<Enrollment>> GetByStudentAsync(Guid studentId, CancellationToken ct = default)
        => await dbContext.Enrollments
            .AsNoTracking()
            .Where(x => x.StudentId == studentId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Enrollment>> GetBySectionAsync(Guid sectionId, CancellationToken ct = default)
        => await dbContext.Enrollments
            .AsNoTracking()
            .Where(x => x.CourseSectionId == sectionId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(Enrollment enrollment, CancellationToken ct = default)
        => await dbContext.Enrollments.AddAsync(enrollment, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);
}
