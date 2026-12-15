using System.Security.Claims;
using CourseReg.API.Security;
using CourseReg.Application.Enrollments;
using CourseReg.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api")]
public class EnrollmentsController(
    EnrollCommandHandler enrollHandler,
    CancelEnrollmentCommandHandler cancelHandler,
    GetMyEnrollmentsQueryHandler myEnrollmentsHandler,
    GetSectionEnrollmentsQueryHandler sectionEnrollmentsHandler,
    GetEnrollmentQrQueryHandler getQrHandler,
    VerifyEnrollmentQrCommandHandler verifyQrHandler) : ControllerBase
{
    [HttpPost("enrollments")]
    [Authorize(Policy = Policies.StudentOnly)]
    [ProducesResponseType<EnrollmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EnrollmentDto>> Enroll([FromBody] EnrollCommand command, CancellationToken ct = default)
    {
        var studentId = GetStudentId();
        var created = await enrollHandler.HandleAsync(studentId, command, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("enrollments/{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct = default)
    {
        var studentId = GetStudentId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        await cancelHandler.HandleAsync(new CancelEnrollmentCommand(id, studentId, isAdmin), ct);
        return NoContent();
    }

    [HttpGet("enrollments/my")]
    [Authorize(Policy = Policies.StudentOnly)]
    [ProducesResponseType<IReadOnlyList<EnrollmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EnrollmentDto>>> GetMy(CancellationToken ct = default)
    {
        var studentId = GetStudentId();
        var result = await myEnrollmentsHandler.HandleAsync(studentId, ct);
        return Ok(result);
    }

    [HttpGet("sections/{id:guid}/enrollments")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<IReadOnlyList<EnrollmentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<EnrollmentDto>>> GetForSection(Guid id, CancellationToken ct = default)
    {
        var result = await sectionEnrollmentsHandler.HandleAsync(id, ct);
        return Ok(result);
    }

    [HttpGet("enrollments/{id:guid}/qr")]
    [Authorize]
    [ProducesResponseType<EnrollmentQrDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnrollmentQrDto>> GetQr(Guid id, CancellationToken ct = default)
    {
        var userId = GetStudentId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await getQrHandler.HandleAsync(new GetEnrollmentQrQuery(id, userId, isAdmin), ct);
        return Ok(result);
    }

    [HttpPost("enrollments/verify-qr")]
    [Authorize]
    [ProducesResponseType<VerifiedEnrollmentQrDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<VerifiedEnrollmentQrDto>> VerifyQr(
        [FromBody] VerifyEnrollmentQrCommand command,
        CancellationToken ct = default)
    {
        var result = await verifyQrHandler.HandleAsync(command, ct);
        return Ok(result);
    }

    private Guid GetStudentId()
    {
        var value = User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAccessException("A valid student identity is required.");
    }
}
