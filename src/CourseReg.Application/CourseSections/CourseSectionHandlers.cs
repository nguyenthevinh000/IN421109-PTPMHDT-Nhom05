using CourseReg.Application.Common;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;

namespace CourseReg.Application.CourseSections;

public record ScheduleSlotDto(DayOfWeek DayOfWeek, int StartPeriod, int EndPeriod, string Room);
public record ScheduleSlotInput(DayOfWeek DayOfWeek, int StartPeriod, int EndPeriod, string Room);

public record CourseSectionDto(
    Guid Id,
    Guid CourseId,
    Guid RegistrationPeriodId,
    string Code,
    string Lecturer,
    int Capacity,
    IReadOnlyList<ScheduleSlotDto> Slots);

public record GetCourseSectionsQuery(
    int Page = 1,
    int PageSize = 10,
    Guid? PeriodId = null,
    Guid? CourseId = null);

public class GetCourseSectionsQueryHandler(ICourseSectionRepository repository)
{
    public async Task<PagedResult<CourseSectionDto>> HandleAsync(
        GetCourseSectionsQuery query,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var (sections, totalCount) = await repository.GetPagedAsync(
            page, pageSize, query.PeriodId, query.CourseId, ct);

        return new PagedResult<CourseSectionDto>(
            sections.Select(ToDto).ToArray(),
            page,
            pageSize,
            totalCount);
    }

    internal static CourseSectionDto ToDto(CourseSection section)
        => new(
            section.Id,
            section.CourseId,
            section.RegistrationPeriodId,
            section.Code,
            section.Lecturer,
            section.Capacity,
            section.Slots.Select(slot =>
                new ScheduleSlotDto(slot.DayOfWeek, slot.StartPeriod, slot.EndPeriod, slot.Room)).ToArray());
}

public record GetCourseSectionByIdQuery(Guid Id);

public class GetCourseSectionByIdQueryHandler(ICourseSectionRepository repository)
{
    public async Task<CourseSectionDto> HandleAsync(
        GetCourseSectionByIdQuery query,
        CancellationToken ct = default)
        => GetCourseSectionsQueryHandler.ToDto(
            await repository.GetByIdAsync(query.Id, ct)
                ?? throw new KeyNotFoundException($"Course section '{query.Id}' was not found."));
}

public record CreateCourseSectionCommand(
    Guid CourseId,
    Guid RegistrationPeriodId,
    string Code,
    string Lecturer,
    int Capacity,
    ScheduleSlotInput ScheduleSlot);

public class CreateCourseSectionCommandHandler(ICourseSectionRepository repository)
{
    public async Task<CourseSectionDto> HandleAsync(
        CreateCourseSectionCommand command,
        CancellationToken ct = default)
    {
        await ValidateReferencesAsync(command.CourseId, command.RegistrationPeriodId, ct);
        var section = CourseSection.Create(
            command.CourseId, command.RegistrationPeriodId, command.Code, command.Lecturer, command.Capacity);
        if (await repository.ExistsByCodeAsync(section.Code, ct: ct))
            throw new DomainException($"Course section code '{section.Code}' already exists.");
        section.AddSlot(CreateSlot(command.ScheduleSlot));

        await repository.AddAsync(section, ct);
        await repository.SaveChangesAsync(ct);
        return GetCourseSectionsQueryHandler.ToDto(section);
    }

    internal async Task ValidateReferencesAsync(Guid courseId, Guid periodId, CancellationToken ct)
    {
        if (!await repository.CourseExistsAsync(courseId, ct))
            throw new KeyNotFoundException($"Course '{courseId}' was not found.");
        if (!await repository.RegistrationPeriodExistsAsync(periodId, ct))
            throw new KeyNotFoundException($"Registration period '{periodId}' was not found.");
    }

    internal static ScheduleSlot CreateSlot(ScheduleSlotInput input)
        => ScheduleSlot.Create(input.DayOfWeek, input.StartPeriod, input.EndPeriod, input.Room);
}

public record UpdateCourseSectionCommand(
    Guid Id,
    Guid CourseId,
    Guid RegistrationPeriodId,
    string Code,
    string Lecturer,
    int Capacity,
    ScheduleSlotInput ScheduleSlot);

public class UpdateCourseSectionCommandHandler(ICourseSectionRepository repository)
{
    public async Task<CourseSectionDto> HandleAsync(
        UpdateCourseSectionCommand command,
        CancellationToken ct = default)
    {
        var section = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Course section '{command.Id}' was not found.");
        if (!await repository.CourseExistsAsync(command.CourseId, ct))
            throw new KeyNotFoundException($"Course '{command.CourseId}' was not found.");
        if (!await repository.RegistrationPeriodExistsAsync(command.RegistrationPeriodId, ct))
            throw new KeyNotFoundException($"Registration period '{command.RegistrationPeriodId}' was not found.");

        var code = command.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (await repository.ExistsByCodeAsync(code, command.Id, ct))
            throw new DomainException($"Course section code '{code}' already exists.");

        section.Update(
            command.CourseId, command.RegistrationPeriodId, code, command.Lecturer, command.Capacity);
        section.SetScheduleSlot(CreateCourseSectionCommandHandler.CreateSlot(command.ScheduleSlot));
        await repository.SaveChangesAsync(ct);
        return GetCourseSectionsQueryHandler.ToDto(section);
    }
}

public record DeleteCourseSectionCommand(Guid Id);

public class DeleteCourseSectionCommandHandler(ICourseSectionRepository repository)
{
    public async Task HandleAsync(DeleteCourseSectionCommand command, CancellationToken ct = default)
    {
        var section = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Course section '{command.Id}' was not found.");
        if (await repository.HasEnrollmentsAsync(command.Id, ct))
            throw new DomainException("A course section with enrollments cannot be deleted.");

        repository.Remove(section);
        await repository.SaveChangesAsync(ct);
    }
}
