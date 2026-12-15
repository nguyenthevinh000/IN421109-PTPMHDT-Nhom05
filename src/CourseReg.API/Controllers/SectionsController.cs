using CourseReg.API.Security;
using CourseReg.Application.Common;
using CourseReg.Application.CourseSections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/sections")]
public class SectionsController(
    GetCourseSectionsQueryHandler getSectionsHandler,
    GetCourseSectionByIdQueryHandler getByIdHandler,
    CreateCourseSectionCommandHandler createHandler,
    UpdateCourseSectionCommandHandler updateHandler,
    DeleteCourseSectionCommandHandler deleteHandler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CourseSectionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CourseSectionDto>>> GetAll(
        [FromQuery] Guid? periodId = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await getSectionsHandler.HandleAsync(
            new GetCourseSectionsQuery(page, pageSize, periodId, courseId), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CourseSectionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseSectionDto>> GetById(Guid id, CancellationToken ct = default)
        => Ok(await getByIdHandler.HandleAsync(new GetCourseSectionByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CourseSectionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseSectionDto>> Create(
        [FromBody] CourseSectionRequest request,
        CancellationToken ct = default)
    {
        var created = await createHandler.HandleAsync(
            new CreateCourseSectionCommand(
                request.CourseId,
                request.RegistrationPeriodId,
                request.Code,
                request.Lecturer,
                request.Capacity,
                new ScheduleSlotInput(
                    request.ScheduleSlot.DayOfWeek,
                    request.ScheduleSlot.StartPeriod,
                    request.ScheduleSlot.EndPeriod,
                    request.ScheduleSlot.Room)),
            ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CourseSectionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseSectionDto>> Update(
        Guid id,
        [FromBody] CourseSectionRequest request,
        CancellationToken ct = default)
        => Ok(await updateHandler.HandleAsync(
            new UpdateCourseSectionCommand(
                id,
                request.CourseId,
                request.RegistrationPeriodId,
                request.Code,
                request.Lecturer,
                request.Capacity,
                new ScheduleSlotInput(
                    request.ScheduleSlot.DayOfWeek,
                    request.ScheduleSlot.StartPeriod,
                    request.ScheduleSlot.EndPeriod,
                    request.ScheduleSlot.Room)),
            ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        await deleteHandler.HandleAsync(new DeleteCourseSectionCommand(id), ct);
        return NoContent();
    }
}

public record CourseSectionRequest(
    Guid CourseId,
    Guid RegistrationPeriodId,
    string Code,
    string Lecturer,
    int Capacity,
    ScheduleSlotRequest ScheduleSlot);

public record ScheduleSlotRequest(DayOfWeek DayOfWeek, int StartPeriod, int EndPeriod, string Room);
