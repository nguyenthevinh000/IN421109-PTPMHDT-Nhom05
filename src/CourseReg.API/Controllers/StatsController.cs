using CourseReg.API.Security;
using CourseReg.Application.Stats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.API.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize(Policy = Policies.AdminOnly)]
public class StatsController(
    GetSectionStatsQueryHandler sectionStatsHandler,
    GetCourseStatsQueryHandler courseStatsHandler) : ControllerBase
{
    [HttpGet("sections")]
    [ProducesResponseType<IReadOnlyList<SectionEnrollmentStatDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<SectionEnrollmentStatDto>>> GetSectionStats(
        [FromQuery] Guid? periodId = null,
        CancellationToken ct = default)
    {
        var result = await sectionStatsHandler.HandleAsync(new GetSectionStatsQuery(periodId), ct);
        return Ok(result);
    }

    [HttpGet("courses")]
    [ProducesResponseType<IReadOnlyList<CourseEnrollmentStatDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<CourseEnrollmentStatDto>>> GetCourseStats(
        [FromQuery] Guid? periodId = null,
        CancellationToken ct = default)
    {
        var result = await courseStatsHandler.HandleAsync(new GetCourseStatsQuery(periodId), ct);
        return Ok(result);
    }
}
