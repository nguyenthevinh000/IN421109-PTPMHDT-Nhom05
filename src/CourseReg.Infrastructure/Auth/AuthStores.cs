using CourseReg.Application.Auth;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Auth;

public class UserAccountStore(
    UserManager<AppUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    CourseRegDbContext db) : IUserAccountStore
{
    public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : await ToUserAccountAsync(user);
    }

    public async Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        return user is null ? null : await ToUserAccountAsync(user);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => db.Users.AnyAsync(u => u.NormalizedEmail == userManager.NormalizeEmail(email), ct);

    public Task<bool> StudentCodeExistsAsync(string studentCode, CancellationToken ct = default)
        => db.Users.AnyAsync(u => u.StudentCode == studentCode, ct);

    public async Task<UserAccount> CreateStudentAsync(
        string email,
        string fullName,
        string studentCode,
        string passwordHash,
        CancellationToken ct = default)
    {
        if (!await roleManager.RoleExistsAsync(AppRoles.Student))
            await roleManager.CreateAsync(new IdentityRole<Guid>(AppRoles.Student));

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            StudentCode = studentCode,
            PasswordHash = passwordHash
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
            throw new DomainException(string.Join("; ", createResult.Errors.Select(e => e.Description)));

        var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Student);
        if (!roleResult.Succeeded)
            throw new DomainException(string.Join("; ", roleResult.Errors.Select(e => e.Description)));

        return new UserAccount(user.Id, user.Email!, user.FullName, user.StudentCode, user.PasswordHash!, AppRoles.Student);
    }

    private async Task<UserAccount> ToUserAccountAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Student;
        return new UserAccount(user.Id, user.Email ?? string.Empty, user.FullName, user.StudentCode, user.PasswordHash ?? string.Empty, role);
    }
}

public class RefreshTokenStore(CourseRegDbContext db) : IRefreshTokenStore
{
    public Task<RefreshToken?> FindByTokenAsync(string token, CancellationToken ct = default)
        => db.RefreshTokens.SingleOrDefaultAsync(r => r.Token == token, ct);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default)
        => await db.RefreshTokens.AddAsync(refreshToken, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => db.SaveChangesAsync(ct);
}
