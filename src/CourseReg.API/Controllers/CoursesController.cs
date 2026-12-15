using CourseReg.API.Security;
using CourseReg.Application.Common;
using CourseReg.Application.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController(
    GetCoursesQueryHandler getCoursesHandler,
    GetCourseByIdQueryHandler getByIdHandler,
    CreateCourseCommandHandler createHandler,
    UpdateCourseCommandHandler updateHandler,
    DeleteCourseCommandHandler deleteHandler,
    AddPrerequisiteCommandHandler addPrerequisiteHandler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CourseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CourseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var result = await getCoursesHandler.HandleAsync(new GetCoursesQuery(page, pageSize), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> GetById(Guid id, CancellationToken ct = default)
        => Ok(await getByIdHandler.HandleAsync(new GetCourseByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CourseDto>> Create(
        [FromBody] CreateCourseCommand command,
        CancellationToken ct = default)
    {
        var created = await createHandler.HandleAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> Update(
        Guid id,
        [FromBody] UpdateCourseRequest request,
        CancellationToken ct = default)
        => Ok(await updateHandler.HandleAsync(
            new UpdateCourseCommand(id, request.Code, request.Name, request.Credits), ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        await deleteHandler.HandleAsync(new DeleteCourseCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/prerequisites")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> AddPrerequisite(
        Guid id,
        [FromBody] AddPrerequisiteRequest request,
        CancellationToken ct = default)
        => Ok(await addPrerequisiteHandler.HandleAsync(
            new AddPrerequisiteCommand(id, request.PrerequisiteCourseId), ct));
}

public record UpdateCourseRequest(string Code, string Name, int Credits);
public record AddPrerequisiteRequest(Guid PrerequisiteCourseId);
