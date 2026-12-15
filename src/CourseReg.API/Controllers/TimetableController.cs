using System.Text;
using CourseReg.API.Security;
using CourseReg.Application.Timetables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/timetable")]
[Authorize(Policy = Policies.StudentOnly)]
public class TimetableController(TimetableExportService exportService) : ControllerBase
{
    [HttpGet("export.ics")]
    [Produces("text/calendar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export(
        [FromQuery] Guid periodId,
        CancellationToken ct = default)
    {
        var studentIdValue = User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(studentIdValue, out var studentId))
            throw new UnauthorizedAccessException("Student identity is unavailable.");

        var calendar = await exportService.GenerateAsync(studentId, periodId, ct);
        return File(
            Encoding.UTF8.GetBytes(calendar),
            "text/calendar",
            $"timetable-{periodId}.ics");
    }
}
