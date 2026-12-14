namespace CourseReg.Application.Stats;

public record SectionEnrollmentStatDto(
    Guid SectionId,
    string SectionCode,
    string CourseCode,
    string CourseName,
    string Lecturer,
    int Capacity,
    int RegisteredCount,
    int WaitlistedCount,
    double FillRatePercent);

public record CourseEnrollmentStatDto(
    Guid CourseId,
    string CourseCode,
    string CourseName,
    int Credits,
    int SectionCount,
    int TotalCapacity,
    int TotalRegistered,
    int TotalWaitlisted,
    double FillRatePercent);

public interface IEnrollmentStatsStore
{
    Task<IReadOnlyList<SectionEnrollmentStatDto>> GetSectionStatsAsync(Guid? periodId, CancellationToken ct = default);
    Task<IReadOnlyList<CourseEnrollmentStatDto>> GetCourseStatsAsync(Guid? periodId, CancellationToken ct = default);
}

public record GetSectionStatsQuery(Guid? PeriodId = null);

public class GetSectionStatsQueryHandler(IEnrollmentStatsStore store)
{
    public Task<IReadOnlyList<SectionEnrollmentStatDto>> HandleAsync(GetSectionStatsQuery query, CancellationToken ct = default)
        => store.GetSectionStatsAsync(query.PeriodId, ct);
}

public record GetCourseStatsQuery(Guid? PeriodId = null);

public class GetCourseStatsQueryHandler(IEnrollmentStatsStore store)
{
    public Task<IReadOnlyList<CourseEnrollmentStatDto>> HandleAsync(GetCourseStatsQuery query, CancellationToken ct = default)
        => store.GetCourseStatsAsync(query.PeriodId, ct);
}
