using CourseReg.API.Security;
using CourseReg.Application.RegistrationPeriods;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/registration-periods")]
public class RegistrationPeriodsController(
    GetRegistrationPeriodsQueryHandler getPeriodsHandler,
    GetRegistrationPeriodByIdQueryHandler getByIdHandler,
    CreateRegistrationPeriodCommandHandler createHandler,
    UpdateRegistrationPeriodCommandHandler updateHandler,
    DeleteRegistrationPeriodCommandHandler deleteHandler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegistrationPeriodDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrationPeriodDto>>> GetAll(CancellationToken ct = default)
        => Ok(await getPeriodsHandler.HandleAsync(new GetRegistrationPeriodsQuery(), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<RegistrationPeriodDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationPeriodDto>> GetById(Guid id, CancellationToken ct = default)
        => Ok(await getByIdHandler.HandleAsync(new GetRegistrationPeriodByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<RegistrationPeriodDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RegistrationPeriodDto>> Create(
        [FromBody] RegistrationPeriodRequest request,
        CancellationToken ct = default)
    {
        var created = await createHandler.HandleAsync(
            new CreateRegistrationPeriodCommand(request.Name, request.StartsAt, request.EndsAt), ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<RegistrationPeriodDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationPeriodDto>> Update(
        Guid id,
        [FromBody] RegistrationPeriodRequest request,
        CancellationToken ct = default)
        => Ok(await updateHandler.HandleAsync(
            new UpdateRegistrationPeriodCommand(id, request.Name, request.StartsAt, request.EndsAt), ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        await deleteHandler.HandleAsync(new DeleteRegistrationPeriodCommand(id), ct);
        return NoContent();
    }
}

public record RegistrationPeriodRequest(string Name, DateTime StartsAt, DateTime EndsAt);
