using CourseReg.Domain.Entities;
using CourseReg.Domain.Events;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;
using CourseReg.Domain.Rules;

namespace CourseReg.Application.Enrollments;

public record EnrollCommand(Guid SectionId);
public record EnrollmentDto(Guid Id, Guid StudentId, Guid CourseSectionId, EnrollmentStatus Status, DateTime CreatedAt);

public class EnrollCommandHandler(
    IEnrollmentRepository repository,
    IEnumerable<IEnrollmentRule> rules,
    TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<EnrollmentDto> HandleAsync(Guid studentId, EnrollCommand command, CancellationToken ct = default)
    {
        if (studentId == Guid.Empty)
            throw new UnauthorizedAccessException("A valid student identity is required.");

        var section = await repository.GetSectionAsync(command.SectionId, ct)
            ?? throw new KeyNotFoundException($"Course section '{command.SectionId}' was not found.");
        var period = await repository.GetPeriodAsync(section.RegistrationPeriodId, ct)
            ?? throw new KeyNotFoundException("Registration period was not found.");
        var course = await repository.GetCourseAsync(section.CourseId, ct)
            ?? throw new KeyNotFoundException("Course was not found.");

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var context = new EnrollmentRuleContext(
            period,
            section,
            course,
            studentId,
            await repository.CountRegisteredAsync(section.Id, ct),
            await repository.HasScheduleConflictAsync(studentId, section.Id, period.Id, ct),
            await repository.ArePrerequisitesMetAsync(studentId, course.Id, ct),
            await repository.IsAlreadyRegisteredForCourseAsync(studentId, course.Id, period.Id, ct),
            now);

        foreach (var rule in rules.Where(r => r.AppliesToWaitlist))
            rule.Validate(context);

        var targetStatus = context.RegisteredCount >= section.Capacity
            ? EnrollmentStatus.Waitlisted
            : EnrollmentStatus.Registered;

        var existing = await repository.GetByStudentAndSectionAsync(studentId, section.Id, ct);
        Enrollment enrollment;
        if (existing is not null)
        {
            existing.ReRegister(now, targetStatus);
            enrollment = existing;
        }
        else
        {
            enrollment = Enrollment.Create(studentId, section.Id, now, targetStatus);
            await repository.AddAsync(enrollment, ct);
        }

        await repository.SaveChangesAsync(ct);

        return ToDto(enrollment);
    }

    public static EnrollmentDto ToDto(Enrollment enrollment)
        => new(enrollment.Id, enrollment.StudentId, enrollment.CourseSectionId, enrollment.Status, enrollment.CreatedAt);
}

public record CancelEnrollmentCommand(Guid EnrollmentId, Guid RequestingUserId, bool IsAdmin);

public class CancelEnrollmentCommandHandler(
    IEnrollmentRepository repository,
    IDomainEventDispatcher? eventDispatcher = null,
    TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task HandleAsync(CancelEnrollmentCommand command, CancellationToken ct = default)
    {
        var enrollment = await repository.GetByIdAsync(command.EnrollmentId, ct)
            ?? throw new KeyNotFoundException($"Enrollment '{command.EnrollmentId}' was not found.");

        if (!command.IsAdmin && enrollment.StudentId != command.RequestingUserId)
            throw new ForbiddenException("The student can only cancel their own enrollment.");

        enrollment.Cancel(_timeProvider.GetUtcNow().UtcDateTime);
        await repository.SaveChangesAsync(ct);

        if (eventDispatcher is not null)
        {
            foreach (var domainEvent in enrollment.DomainEvents.ToList())
            {
                if (domainEvent is EnrollmentCancelledEvent cancelledEvent)
                    await eventDispatcher.DispatchAsync(cancelledEvent, ct);
            }
        }

        enrollment.ClearDomainEvents();
    }
}

public class GetMyEnrollmentsQueryHandler(IEnrollmentRepository repository)
{
    public async Task<IReadOnlyList<EnrollmentDto>> HandleAsync(Guid studentId, CancellationToken ct = default)
    {
        var enrollments = await repository.GetByStudentAsync(studentId, ct);
        return enrollments.Select(EnrollCommandHandler.ToDto).ToList();
    }
}

public class GetSectionEnrollmentsQueryHandler(IEnrollmentRepository repository)
{
    public async Task<IReadOnlyList<EnrollmentDto>> HandleAsync(Guid sectionId, CancellationToken ct = default)
    {
        var enrollments = await repository.GetBySectionAsync(sectionId, ct);
        return enrollments.Select(EnrollCommandHandler.ToDto).ToList();
    }
}
