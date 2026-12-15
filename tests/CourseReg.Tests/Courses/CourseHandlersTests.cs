using CourseReg.Application.Courses;
using CourseReg.Application.Common;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Courses;

public class CourseHandlersTests
{
    private readonly Mock<ICourseRepository> _repository = new();

    [Fact]
    public async Task GetCourses_ClampsPageAndPageSize()
    {
        var course = Course.Create("IN4211", "Software Development", 3);
        _repository.Setup(repository => repository.GetPagedAsync(1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Course>)[course], 1));

        var result = await new GetCoursesQueryHandler(_repository.Object)
            .HandleAsync(new GetCoursesQuery(-1, 500));

        result.Should().BeEquivalentTo(new PagedResult<CourseDto>(
            [new CourseDto(course.Id, "IN4211", "Software Development", 3, [])],
            1,
            100,
            1));
    }

    [Fact]
    public async Task GetCourseById_MissingCourse_ThrowsNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        await FluentActions.Invoking(() => new GetCourseByIdQueryHandler(_repository.Object)
                .HandleAsync(new GetCourseByIdQuery(id)))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task CreateCourse_NormalizesCodeAndPersists()
    {
        _repository.Setup(repository => repository.ExistsByCodeAsync(
                "IN4211", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await new CreateCourseCommandHandler(_repository.Object)
            .HandleAsync(new CreateCourseCommand(" in4211 ", "Software Development", 3));

        result.Code.Should().Be("IN4211");
        _repository.Verify(repository => repository.AddAsync(
            It.Is<Course>(course => course.Code == "IN4211"), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateCourse_DuplicateCode_ThrowsDomainException()
    {
        _repository.Setup(repository => repository.ExistsByCodeAsync(
                "IN4211", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await FluentActions.Invoking(() => new CreateCourseCommandHandler(_repository.Object)
                .HandleAsync(new CreateCourseCommand("in4211", "Software Development", 3)))
            .Should().ThrowAsync<DomainException>();

        _repository.Verify(repository => repository.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateCourse_ChangesCourseAndAllowsItsExistingCode()
    {
        var course = Course.Create("IN4211", "Old Name", 3);
        _repository.Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repository.Setup(repository => repository.ExistsByCodeAsync(
                "IN4211", course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await new UpdateCourseCommandHandler(_repository.Object)
            .HandleAsync(new UpdateCourseCommand(course.Id, "in4211", "New Name", 4));

        result.Name.Should().Be("New Name");
        result.Credits.Should().Be(4);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteCourse_RemovesAndPersistsCourse()
    {
        var course = Course.Create("IN4211", "Software Development", 3);
        _repository.Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        await new DeleteCourseCommandHandler(_repository.Object)
            .HandleAsync(new DeleteCourseCommand(course.Id));

        _repository.Verify(repository => repository.Remove(course), Times.Once);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddPrerequisite_RejectsSelfReference()
    {
        var course = Course.Create("IN4211", "Software Development", 3);
        _repository.Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repository.Setup(repository => repository.ExistsByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await FluentActions.Invoking(() => new AddPrerequisiteCommandHandler(_repository.Object)
                .HandleAsync(new AddPrerequisiteCommand(course.Id, course.Id)))
            .Should().ThrowAsync<DomainException>();

        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddPrerequisite_AddsExistingCourse()
    {
        var course = Course.Create("IN4211", "Software Development", 3);
        var prerequisite = Course.Create("IN4201", "Programming Fundamentals", 3);
        _repository.Setup(repository => repository.GetByIdAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repository.Setup(repository => repository.ExistsByIdAsync(prerequisite.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await new AddPrerequisiteCommandHandler(_repository.Object)
            .HandleAsync(new AddPrerequisiteCommand(course.Id, prerequisite.Id));

        result.PrerequisiteCourseIds.Should().ContainSingle().Which.Should().Be(prerequisite.Id);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
