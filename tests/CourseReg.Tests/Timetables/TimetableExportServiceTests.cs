using System.Text;
using CourseReg.Application.Timetables;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Timetables;

public class TimetableExportServiceTests
{
    [Fact]
    public async Task GenerateAsync_ProducesRecurringEscapedAndFoldedCalendar()
    {
        var periodId = Guid.NewGuid();
        var enrollmentId = Guid.NewGuid();
        var periodStart = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = new DateTime(2027, 1, 14, 16, 59, 0, DateTimeKind.Utc);
        var repository = new Mock<ITimetableExportRepository>();
        repository.Setup(item => item.GetRegisteredTimetableAsync(
                It.IsAny<Guid>(), periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TimetablePeriodData(
                periodId,
                "Semester 1, 2027",
                periodStart,
                periodEnd,
                [
                    new TimetableSection(
                        enrollmentId,
                        "IN4211",
                        "Advanced Systems, Databases; and Development",
                        "IN4211-01",
                        [new TimetableScheduleSlot(DayOfWeek.Monday, 1, 3, "Room A, Building 1")])
                ]));

        var calendar = await new TimetableExportService(repository.Object)
            .GenerateAsync(Guid.NewGuid(), periodId);

        calendar.Should().StartWith("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n");
        calendar.Should().Contain("BEGIN:VEVENT\r\n");
        calendar.Should().Contain("DTSTART:20270104T000000Z\r\n");
        calendar.Should().Contain("DTEND:20270104T024000Z\r\n");
        calendar.Should().Contain("RRULE:FREQ=WEEKLY;UNTIL=20270114T165959Z\r\n");
        calendar.Should().Contain("Advanced Systems\\, Databases\\; and Development");
        calendar.Should().Contain("LOCATION:Room A\\, Building 1\r\n");
        calendar.Should().EndWith("END:VCALENDAR\r\n");
        calendar.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
            .Should().OnlyContain(line => Encoding.UTF8.GetByteCount(line) <= 75);
        calendar.Replace("\r\n", string.Empty, StringComparison.Ordinal).Should().NotContain("\n");
    }

    [Fact]
    public async Task GenerateAsync_UnknownPeriod_ThrowsNotFound()
    {
        var periodId = Guid.NewGuid();
        var repository = new Mock<ITimetableExportRepository>();
        repository.Setup(item => item.GetRegisteredTimetableAsync(
                It.IsAny<Guid>(), periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimetablePeriodData?)null);

        await FluentActions.Invoking(() => new TimetableExportService(repository.Object)
                .GenerateAsync(Guid.NewGuid(), periodId))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GenerateAsync_UsesOfficialEveningBlockTimes()
    {
        var periodId = Guid.NewGuid();
        var repository = new Mock<ITimetableExportRepository>();
        repository.Setup(item => item.GetRegisteredTimetableAsync(
                It.IsAny<Guid>(), periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TimetablePeriodData(
                periodId,
                "Evening classes",
                new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 14, 16, 59, 0, DateTimeKind.Utc),
                [
                    new TimetableSection(
                        Guid.NewGuid(),
                        "IN4211",
                        "Software Development",
                        "IN4211-01",
                        [new TimetableScheduleSlot(DayOfWeek.Monday, 12, 14, "B1.101")])
                ]));

        var calendar = await new TimetableExportService(repository.Object)
            .GenerateAsync(Guid.NewGuid(), periodId);

        calendar.Should().Contain("DTSTART:20270104T103000Z\r\n");
        calendar.Should().Contain("DTEND:20270104T130000Z\r\n");
    }

    [Fact]
    public async Task GenerateAsync_UnsupportedPeriodTime_ThrowsDomainException()
    {
        var periodId = Guid.NewGuid();
        var repository = new Mock<ITimetableExportRepository>();
        repository.Setup(item => item.GetRegisteredTimetableAsync(
                It.IsAny<Guid>(), periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TimetablePeriodData(
                periodId,
                "Period 15",
                new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 14, 16, 59, 0, DateTimeKind.Utc),
                [
                    new TimetableSection(
                        Guid.NewGuid(),
                        "IN4211",
                        "Software Development",
                        "IN4211-01",
                        [new TimetableScheduleSlot(DayOfWeek.Monday, 15, 15, "B1.101")])
                ]));

        await FluentActions.Invoking(() => new TimetableExportService(repository.Object)
                .GenerateAsync(Guid.NewGuid(), periodId))
            .Should().ThrowAsync<CourseReg.Domain.Exceptions.DomainException>();
    }
}
