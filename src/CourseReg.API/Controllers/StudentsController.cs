using CourseReg.API.Security;
using CourseReg.Application.Common;
using CourseReg.Application.Students;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/students")]
[Authorize(Policy = Policies.AdminOnly)]
public class StudentsController(
    GetStudentsQueryHandler getStudentsHandler,
    GetStudentByIdQueryHandler getByIdHandler,
    CreateStudentCommandHandler createHandler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<StudentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<StudentDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var result = await getStudentsHandler.HandleAsync(new GetStudentsQuery(page, pageSize, search), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<StudentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDto>> GetById(Guid id, CancellationToken ct = default)
    {
        var student = await getByIdHandler.HandleAsync(new GetStudentByIdQuery(id), ct);
        return Ok(student);
    }

    [HttpPost]
    [ProducesResponseType<StudentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StudentDto>> Create([FromBody] CreateStudentCommand command, CancellationToken ct = default)
    {
        var created = await createHandler.HandleAsync(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
