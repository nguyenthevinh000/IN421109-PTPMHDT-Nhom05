using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;

namespace CourseReg.Application.RegistrationPeriods;

public record RegistrationPeriodDto(Guid Id, string Name, DateTime StartsAt, DateTime EndsAt);

public record GetRegistrationPeriodsQuery;

public class GetRegistrationPeriodsQueryHandler(IRegistrationPeriodRepository repository)
{
    public async Task<IReadOnlyList<RegistrationPeriodDto>> HandleAsync(
        GetRegistrationPeriodsQuery query,
        CancellationToken ct = default)
    {
        var periods = await repository.GetAllAsync(ct);
        return periods.Select(ToDto).ToArray();
    }

    internal static RegistrationPeriodDto ToDto(RegistrationPeriod period)
        => new(period.Id, period.Name, period.StartsAt, period.EndsAt);
}

public record GetRegistrationPeriodByIdQuery(Guid Id);

public class GetRegistrationPeriodByIdQueryHandler(IRegistrationPeriodRepository repository)
{
    public async Task<RegistrationPeriodDto> HandleAsync(
        GetRegistrationPeriodByIdQuery query,
        CancellationToken ct = default)
        => GetRegistrationPeriodsQueryHandler.ToDto(
            await repository.GetByIdAsync(query.Id, ct)
                ?? throw new KeyNotFoundException($"Registration period '{query.Id}' was not found."));
}

public record CreateRegistrationPeriodCommand(string Name, DateTime StartsAt, DateTime EndsAt);

public class CreateRegistrationPeriodCommandHandler(IRegistrationPeriodRepository repository)
{
    public async Task<RegistrationPeriodDto> HandleAsync(
        CreateRegistrationPeriodCommand command,
        CancellationToken ct = default)
    {
        var period = RegistrationPeriod.Create(command.Name, command.StartsAt, command.EndsAt);
        await repository.AddAsync(period, ct);
        await repository.SaveChangesAsync(ct);
        return GetRegistrationPeriodsQueryHandler.ToDto(period);
    }
}

public record UpdateRegistrationPeriodCommand(Guid Id, string Name, DateTime StartsAt, DateTime EndsAt);

public class UpdateRegistrationPeriodCommandHandler(IRegistrationPeriodRepository repository)
{
    public async Task<RegistrationPeriodDto> HandleAsync(
        UpdateRegistrationPeriodCommand command,
        CancellationToken ct = default)
    {
        var period = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Registration period '{command.Id}' was not found.");
        period.Update(command.Name, command.StartsAt, command.EndsAt);
        await repository.SaveChangesAsync(ct);
        return GetRegistrationPeriodsQueryHandler.ToDto(period);
    }
}

public record DeleteRegistrationPeriodCommand(Guid Id);

public class DeleteRegistrationPeriodCommandHandler(IRegistrationPeriodRepository repository)
{
    public async Task HandleAsync(DeleteRegistrationPeriodCommand command, CancellationToken ct = default)
    {
        var period = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Registration period '{command.Id}' was not found.");
        if (await repository.HasSectionsAsync(command.Id, ct))
            throw new DomainException("A registration period with course sections cannot be deleted.");

        repository.Remove(period);
        await repository.SaveChangesAsync(ct);
    }
}
