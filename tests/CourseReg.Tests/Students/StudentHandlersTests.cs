using CourseReg.Application.Auth;
using CourseReg.Application.Common;
using CourseReg.Application.Students;
using CourseReg.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Students;

public class StudentHandlersTests
{
    private readonly Mock<IStudentStore> _studentStore = new();
    private readonly Mock<IUserAccountStore> _userStore = new();
    private readonly Mock<IPasswordHasher> _hasher = new();

    [Fact]
    public async Task GetStudents_ClampsInvalidPageAndPageSize()
    {
        var expected = new PagedResult<StudentDto>([], 1, 100, 0);
        _studentStore.Setup(x => x.GetPagedAsync(1, 100, "vinh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var handler = new GetStudentsQueryHandler(_studentStore.Object);
        var result = await handler.HandleAsync(new GetStudentsQuery(Page: -5, PageSize: 500, Search: "  vinh  "));

        result.Should().Be(expected);
        _studentStore.Verify(x => x.GetPagedAsync(1, 100, "vinh", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetStudentById_NotFound_ThrowsKeyNotFoundException()
    {
        var id = Guid.NewGuid();
        _studentStore.Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentDto?)null);

        var handler = new GetStudentByIdQueryHandler(_studentStore.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new GetStudentByIdQuery(id)))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task CreateStudent_ValidCommand_HashesPasswordAndReturnsDto()
    {
        var user = new UserAccount(Guid.NewGuid(), "newsv@dthu.edu.vn", "New Student", "0024419999", "argon2-hash", "Student");
        _userStore.Setup(x => x.EmailExistsAsync("newsv@dthu.edu.vn", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _userStore.Setup(x => x.StudentCodeExistsAsync("0024419999", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _hasher.Setup(x => x.Hash("StrongPass123!")).Returns("argon2-hash");
        _userStore.Setup(x => x.CreateStudentAsync("newsv@dthu.edu.vn", "New Student", "0024419999", "argon2-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var handler = new CreateStudentCommandHandler(_userStore.Object, _hasher.Object);
        var dto = await handler.HandleAsync(new CreateStudentCommand("NewSV@dthu.edu.vn", "StrongPass123!", "New Student", "0024419999"));

        dto.Id.Should().Be(user.Id);
        dto.Email.Should().Be("newsv@dthu.edu.vn");
        dto.StudentCode.Should().Be("0024419999");
    }

    [Fact]
    public async Task CreateStudent_DuplicateStudentCode_ThrowsDomainException()
    {
        _userStore.Setup(x => x.EmailExistsAsync("a@dthu.edu.vn", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _userStore.Setup(x => x.StudentCodeExistsAsync("0024417794", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var handler = new CreateStudentCommandHandler(_userStore.Object, _hasher.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new CreateStudentCommand("a@dthu.edu.vn", "StrongPass123!", "Name", "0024417794")))
            .Should().ThrowAsync<DomainException>();
    }
}
