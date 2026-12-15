using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using CourseReg.Domain.Rules;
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
                && (x.Status == EnrollmentStatus.Registered || x.Status == EnrollmentStatus.Waitlisted))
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

        return ScheduleConflictChecker.HasConflict(target, existingSections);
    }

    public async Task<bool> ArePrerequisitesMetAsync(Guid studentId, Guid courseId, CancellationToken ct = default)
    {
        var course = await dbContext.Courses
            .Include(x => x.Prerequisites)
            .FirstOrDefaultAsync(x => x.Id == courseId, ct);

        if (course is null || course.Prerequisites.Count == 0)
            return true;

        var prerequisiteIds = course.Prerequisites
            .Select(x => x.PrerequisiteCourseId)
            .ToList();

        var completedCourses = await dbContext.CompletedCourses
            .Where(x => x.StudentId == studentId && prerequisiteIds.Contains(x.CourseId))
            .ToListAsync(ct);

        return PrerequisiteChecker.AreMet(course, completedCourses);
    }

    public Task<bool> IsAlreadyRegisteredForCourseAsync(Guid studentId, Guid courseId, Guid periodId, CancellationToken ct = default)
        => dbContext.Enrollments
            .Where(x => x.StudentId == studentId
                && (x.Status == EnrollmentStatus.Registered || x.Status == EnrollmentStatus.Waitlisted)
                && x.CourseSectionId != Guid.Empty)
            .Join(dbContext.CourseSections.Where(x => x.CourseId == courseId && x.RegistrationPeriodId == periodId),
                x => x.CourseSectionId,
                x => x.Id,
                (enrollment, section) => enrollment.Id)
            .AnyAsync(ct);

    public Task<Enrollment?> GetByIdAsync(Guid enrollmentId, CancellationToken ct = default)
        => dbContext.Enrollments.FirstOrDefaultAsync(x => x.Id == enrollmentId, ct);

    public Task<Enrollment?> GetByStudentAndSectionAsync(Guid studentId, Guid sectionId, CancellationToken ct = default)
        => dbContext.Enrollments.FirstOrDefaultAsync(
            x => x.StudentId == studentId && x.CourseSectionId == sectionId, ct);

    public Task<Enrollment?> GetEarliestWaitlistedAsync(Guid sectionId, CancellationToken ct = default)
        => dbContext.Enrollments
            .Where(x => x.CourseSectionId == sectionId && x.Status == EnrollmentStatus.Waitlisted)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);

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
