using CourseReg.Application.RegistrationPeriods;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.RegistrationPeriods;

public class RegistrationPeriodHandlersTests
{
    private readonly Mock<IRegistrationPeriodRepository> _repository = new();

    [Fact]
    public async Task GetPeriods_ReturnsRepositoryResults()
    {
        var period = RegistrationPeriod.Create(
            "HK1 2026-2027",
            new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));
        _repository.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<RegistrationPeriod>)[period]);

        var result = await new GetRegistrationPeriodsQueryHandler(_repository.Object)
            .HandleAsync(new GetRegistrationPeriodsQuery());

        result.Should().ContainSingle().Which.Id.Should().Be(period.Id);
    }

    [Fact]
    public async Task CreatePeriod_PersistsPeriod()
    {
        var start = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        _repository.Setup(repository => repository.AddAsync(
                It.IsAny<RegistrationPeriod>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await new CreateRegistrationPeriodCommandHandler(_repository.Object)
            .HandleAsync(new CreateRegistrationPeriodCommand("HK1", start, start.AddDays(30)));

        result.Name.Should().Be("HK1");
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePeriod_ChangesPeriod()
    {
        var start = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        var period = RegistrationPeriod.Create("HK1", start, start.AddDays(30));
        _repository.Setup(repository => repository.GetByIdAsync(period.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(period);

        var result = await new UpdateRegistrationPeriodCommandHandler(_repository.Object)
            .HandleAsync(new UpdateRegistrationPeriodCommand(period.Id, "HK1 Revised", start, start.AddDays(45)));

        result.Name.Should().Be("HK1 Revised");
        result.EndsAt.Should().Be(start.AddDays(45));
    }

    [Fact]
    public async Task DeletePeriodWithSections_IsRejected()
    {
        var start = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        var period = RegistrationPeriod.Create("HK1", start, start.AddDays(30));
        _repository.Setup(repository => repository.GetByIdAsync(period.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(period);
        _repository.Setup(repository => repository.HasSectionsAsync(period.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await FluentActions.Invoking(() => new DeleteRegistrationPeriodCommandHandler(_repository.Object)
                .HandleAsync(new DeleteRegistrationPeriodCommand(period.Id)))
            .Should().ThrowAsync<CourseReg.Domain.Exceptions.DomainException>();
        _repository.Verify(repository => repository.Remove(It.IsAny<RegistrationPeriod>()), Times.Never);
    }
}
