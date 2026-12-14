using CourseReg.Application.Auth;
using CourseReg.Application.Common;
using CourseReg.Domain.Exceptions;

namespace CourseReg.Application.Students;

public record StudentDto(Guid Id, string Email, string FullName, string StudentCode);

public interface IStudentStore
{
    Task<PagedResult<StudentDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct = default);
    Task<StudentDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
}

public record GetStudentsQuery(int Page = 1, int PageSize = 10, string? Search = null);

public class GetStudentsQueryHandler(IStudentStore store)
{
    public Task<PagedResult<StudentDto>> HandleAsync(GetStudentsQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        return store.GetPagedAsync(page, pageSize, query.Search?.Trim(), ct);
    }
}

public record GetStudentByIdQuery(Guid Id);

public class GetStudentByIdQueryHandler(IStudentStore store)
{
    public async Task<StudentDto> HandleAsync(GetStudentByIdQuery query, CancellationToken ct = default)
        => await store.GetByIdAsync(query.Id, ct)
            ?? throw new KeyNotFoundException($"Student '{query.Id}' was not found.");
}

public record CreateStudentCommand(string Email, string Password, string FullName, string StudentCode);

public class CreateStudentCommandHandler(
    IUserAccountStore users,
    IPasswordHasher passwordHasher)
{
    public async Task<StudentDto> HandleAsync(CreateStudentCommand command, CancellationToken ct = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var fullName = command.FullName?.Trim() ?? string.Empty;
        var studentCode = command.StudentCode?.Trim().ToUpperInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("A valid email address is required.");
        if (string.IsNullOrEmpty(command.Password) || command.Password.Length < 8)
            throw new DomainException("Password must be at least 8 characters long.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");
        if (string.IsNullOrWhiteSpace(studentCode))
            throw new DomainException("Student code is required.");

        if (await users.EmailExistsAsync(email, ct))
            throw new DomainException("Email is already registered.");
        if (await users.StudentCodeExistsAsync(studentCode, ct))
            throw new DomainException("Student code is already registered.");

        var passwordHash = passwordHasher.Hash(command.Password);
        var created = await users.CreateStudentAsync(email, fullName, studentCode, passwordHash, ct);

        return new StudentDto(created.Id, created.Email, created.FullName, created.StudentCode ?? string.Empty);
    }
}
