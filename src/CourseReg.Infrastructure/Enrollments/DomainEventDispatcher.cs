using CourseReg.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Infrastructure.Enrollments;

public class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    public async Task DispatchAsync<TEvent>(TEvent domainEvent, CancellationToken ct = default)
        where TEvent : IDomainEvent
    {
        var handlers = serviceProvider.GetServices<IDomainEventHandler<TEvent>>();
        foreach (var handler in handlers)
            await handler.HandleAsync(domainEvent, ct);
    }
}
