using CourseReg.Application.Stats;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Stats;

public class EnrollmentStatsHandlersTests
{
    private readonly Mock<IEnrollmentStatsStore> _store = new();

    [Fact]
    public async Task GetSectionStats_DelegatesPeriodFilterToStore()
    {
        var periodId = Guid.NewGuid();
        var expected = new List<SectionEnrollmentStatDto>
        {
            new(Guid.NewGuid(), "IN4211-01", "IN4211", "OOP", "ThS. Kiet", 40, 20, 0, 50.0)
        };
        _store.Setup(x => x.GetSectionStatsAsync(periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var handler = new GetSectionStatsQueryHandler(_store.Object);
        var result = await handler.HandleAsync(new GetSectionStatsQuery(periodId));

        result.Should().BeEquivalentTo(expected);
        _store.Verify(x => x.GetSectionStatsAsync(periodId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCourseStats_DelegatesPeriodFilterToStore()
    {
        var expected = new List<CourseEnrollmentStatDto>
        {
            new(Guid.NewGuid(), "IN4211", "OOP", 3, 2, 80, 60, 2, 75.0)
        };
        _store.Setup(x => x.GetCourseStatsAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var handler = new GetCourseStatsQueryHandler(_store.Object);
        var result = await handler.HandleAsync(new GetCourseStatsQuery(null));

        result.Should().BeEquivalentTo(expected);
        _store.Verify(x => x.GetCourseStatsAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
