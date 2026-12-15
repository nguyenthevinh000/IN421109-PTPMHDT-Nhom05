using CourseReg.Application.CourseSections;
using CourseReg.Application.Common;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.CourseSections;

public class CourseSectionHandlersTests
{
    private readonly Mock<ICourseSectionRepository> _repository = new();

    [Fact]
    public async Task GetSections_ClampsPagingAndPreservesFilters()
    {
        var section = CourseSection.Create(
            Guid.NewGuid(), Guid.NewGuid(), "IN4211-01", "Lecturer", 40);
        section.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "B1.101"));
        _repository.Setup(repository => repository.GetPagedAsync(
                1, 100, section.RegistrationPeriodId, section.CourseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseSection>)[section], 1));

        var result = await new GetCourseSectionsQueryHandler(_repository.Object)
            .HandleAsync(new GetCourseSectionsQuery(
                -2, 500, section.RegistrationPeriodId, section.CourseId));

        result.Should().BeEquivalentTo(new PagedResult<CourseSectionDto>(
            [new CourseSectionDto(
                section.Id,
                section.CourseId,
                section.RegistrationPeriodId,
                "IN4211-01",
                "Lecturer",
                40,
                [new ScheduleSlotDto(DayOfWeek.Monday, 1, 3, "B1.101")])],
            1,
            100,
            1));
    }

    [Fact]
    public async Task CreateSection_AddsScheduleAndPersists()
    {
        var courseId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        _repository.Setup(repository => repository.CourseExistsAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(repository => repository.RegistrationPeriodExistsAsync(periodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(repository => repository.ExistsByCodeAsync(
                "IN4211-01", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await new CreateCourseSectionCommandHandler(_repository.Object)
            .HandleAsync(new CreateCourseSectionCommand(
                courseId,
                periodId,
                "in4211-01",
                "Lecturer",
                40,
                new ScheduleSlotInput(DayOfWeek.Monday, 1, 3, "B1.101")));

        result.Code.Should().Be("IN4211-01");
        result.Slots.Should().ContainSingle()
            .Which.Should().Be(new ScheduleSlotDto(DayOfWeek.Monday, 1, 3, "B1.101"));
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateSection_ReplacesSchedule()
    {
        var section = CourseSection.Create(
            Guid.NewGuid(), Guid.NewGuid(), "IN4211-01", "Old Lecturer", 40);
        section.AddSlot(ScheduleSlot.Create(DayOfWeek.Monday, 1, 3, "B1.101"));
        _repository.Setup(repository => repository.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(section);
        _repository.Setup(repository => repository.CourseExistsAsync(section.CourseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(repository => repository.RegistrationPeriodExistsAsync(
                section.RegistrationPeriodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repository.Setup(repository => repository.ExistsByCodeAsync(
                "IN4211-01", section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await new UpdateCourseSectionCommandHandler(_repository.Object)
            .HandleAsync(new UpdateCourseSectionCommand(
                section.Id,
                section.CourseId,
                section.RegistrationPeriodId,
                "in4211-01",
                "New Lecturer",
                50,
                new ScheduleSlotInput(DayOfWeek.Tuesday, 4, 6, "C1.204")));

        result.Lecturer.Should().Be("New Lecturer");
        result.Capacity.Should().Be(50);
        result.Slots.Should().ContainSingle()
            .Which.Should().Be(new ScheduleSlotDto(DayOfWeek.Tuesday, 4, 6, "C1.204"));
    }

    [Fact]
    public async Task DeleteSectionWithEnrollments_IsRejected()
    {
        var section = CourseSection.Create(
            Guid.NewGuid(), Guid.NewGuid(), "IN4211-01", "Lecturer", 40);
        _repository.Setup(repository => repository.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(section);
        _repository.Setup(repository => repository.HasEnrollmentsAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await FluentActions.Invoking(() => new DeleteCourseSectionCommandHandler(_repository.Object)
                .HandleAsync(new DeleteCourseSectionCommand(section.Id)))
            .Should().ThrowAsync<CourseReg.Domain.Exceptions.DomainException>();
        _repository.Verify(repository => repository.Remove(It.IsAny<CourseSection>()), Times.Never);
    }
}
