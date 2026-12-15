using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Events;

public interface IDomainEvent;

public record EnrollmentCancelledEvent(
    Guid EnrollmentId,
    Guid CourseSectionId,
    EnrollmentStatus PreviousStatus,
    DateTime OccurredAt) : IDomainEvent;

public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken ct = default);
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync<TEvent>(TEvent domainEvent, CancellationToken ct = default) where TEvent : IDomainEvent;
}
