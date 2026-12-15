using CourseReg.Domain.Entities;
using CourseReg.Domain.Events;
using CourseReg.Domain.Repositories;

namespace CourseReg.Application.Enrollments;

public class WaitlistService(IEnrollmentRepository repository)
    : IDomainEventHandler<EnrollmentCancelledEvent>
{
    public async Task HandleAsync(EnrollmentCancelledEvent domainEvent, CancellationToken ct = default)
    {
        if (domainEvent.PreviousStatus != EnrollmentStatus.Registered)
            return;

        var section = await repository.GetSectionAsync(domainEvent.CourseSectionId, ct);
        if (section is null)
            return;

        var registeredCount = await repository.CountRegisteredAsync(section.Id, ct);
        if (registeredCount >= section.Capacity)
            return;

        var nextWaitlisted = await repository.GetEarliestWaitlistedAsync(section.Id, ct);
        if (nextWaitlisted is null)
            return;

        nextWaitlisted.PromoteFromWaitlist();
        await repository.SaveChangesAsync(ct);
    }
}
