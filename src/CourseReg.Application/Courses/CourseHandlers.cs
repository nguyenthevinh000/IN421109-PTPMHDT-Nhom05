using CourseReg.Application.Common;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;

namespace CourseReg.Application.Courses;

public record CourseDto(
    Guid Id,
    string Code,
    string Name,
    int Credits,
    IReadOnlyList<Guid> PrerequisiteCourseIds);

public record GetCoursesQuery(int Page = 1, int PageSize = 10);

public class GetCoursesQueryHandler(ICourseRepository repository)
{
    public async Task<PagedResult<CourseDto>> HandleAsync(GetCoursesQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var (courses, totalCount) = await repository.GetPagedAsync(page, pageSize, ct);

        return new PagedResult<CourseDto>(
            courses.Select(ToDto).ToArray(),
            page,
            pageSize,
            totalCount);
    }

    internal static CourseDto ToDto(Course course)
        => new(course.Id, course.Code, course.Name, course.Credits,
            course.Prerequisites.Select(prerequisite => prerequisite.PrerequisiteCourseId).ToArray());
}

public record GetCourseByIdQuery(Guid Id);

public class GetCourseByIdQueryHandler(ICourseRepository repository)
{
    public async Task<CourseDto> HandleAsync(GetCourseByIdQuery query, CancellationToken ct = default)
        => GetCoursesQueryHandler.ToDto(
            await repository.GetByIdAsync(query.Id, ct)
                ?? throw new KeyNotFoundException($"Course '{query.Id}' was not found."));
}

public record CreateCourseCommand(string Code, string Name, int Credits);

public class CreateCourseCommandHandler(ICourseRepository repository)
{
    public async Task<CourseDto> HandleAsync(CreateCourseCommand command, CancellationToken ct = default)
    {
        var course = Course.Create(command.Code, command.Name, command.Credits);
        if (await repository.ExistsByCodeAsync(course.Code, ct: ct))
            throw new DomainException($"Course code '{course.Code}' already exists.");

        await repository.AddAsync(course, ct);
        await repository.SaveChangesAsync(ct);
        return GetCoursesQueryHandler.ToDto(course);
    }
}

public record UpdateCourseCommand(Guid Id, string Code, string Name, int Credits);

public class UpdateCourseCommandHandler(ICourseRepository repository)
{
    public async Task<CourseDto> HandleAsync(UpdateCourseCommand command, CancellationToken ct = default)
    {
        var course = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Course '{command.Id}' was not found.");
        var code = Course.NormalizeCode(command.Code);
        if (await repository.ExistsByCodeAsync(code, command.Id, ct))
            throw new DomainException($"Course code '{code}' already exists.");

        course.Update(command.Code, command.Name, command.Credits);
        await repository.SaveChangesAsync(ct);
        return GetCoursesQueryHandler.ToDto(course);
    }
}

public record DeleteCourseCommand(Guid Id);

public class DeleteCourseCommandHandler(ICourseRepository repository)
{
    public async Task HandleAsync(DeleteCourseCommand command, CancellationToken ct = default)
    {
        var course = await repository.GetByIdAsync(command.Id, ct)
            ?? throw new KeyNotFoundException($"Course '{command.Id}' was not found.");

        repository.Remove(course);
        await repository.SaveChangesAsync(ct);
    }
}

public record AddPrerequisiteCommand(Guid CourseId, Guid PrerequisiteCourseId);

public class AddPrerequisiteCommandHandler(ICourseRepository repository)
{
    public async Task<CourseDto> HandleAsync(AddPrerequisiteCommand command, CancellationToken ct = default)
    {
        var course = await repository.GetByIdAsync(command.CourseId, ct)
            ?? throw new KeyNotFoundException($"Course '{command.CourseId}' was not found.");
        if (!await repository.ExistsByIdAsync(command.PrerequisiteCourseId, ct))
            throw new KeyNotFoundException($"Prerequisite course '{command.PrerequisiteCourseId}' was not found.");

        course.AddPrerequisite(command.PrerequisiteCourseId);
        await repository.SaveChangesAsync(ct);
        return GetCoursesQueryHandler.ToDto(course);
    }
}
