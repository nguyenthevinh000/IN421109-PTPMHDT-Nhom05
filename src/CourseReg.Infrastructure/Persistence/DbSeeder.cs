using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using IAppPasswordHasher = CourseReg.Application.Auth.IPasswordHasher;

namespace CourseReg.Infrastructure.Persistence;

public static class DbSeeder
{
    public const string DefaultAdminEmail = "admin@dthu.edu.vn";
    public const string DefaultAdminPassword = "Admin@12345";
    public const string DefaultStudentPassword = "Student@123";

    private static readonly (string StudentCode, string FullName, string Email)[] SampleStudents =
    [
        ("0024417794", "Nguyen The Vinh", "0024417794@student.dthu.edu.vn"),
        ("0024417865", "Nguyen Thi Ngoc Thanh", "0024417865@student.dthu.edu.vn"),
        ("0024417924", "Tran Huu Loi", "0024417924@student.dthu.edu.vn"),
        ("0024410101", "Le Minh Quan", "0024410101@student.dthu.edu.vn"),
        ("0024410102", "Pham Thi Thu Ha", "0024410102@student.dthu.edu.vn"),
        ("0024410103", "Vo Hoang Nam", "0024410103@student.dthu.edu.vn"),
        ("0024410104", "Dang Ngoc Tram", "0024410104@student.dthu.edu.vn"),
        ("0024410105", "Bui Quoc Khanh", "0024410105@student.dthu.edu.vn"),
        ("0024410106", "Huynh Gia Bao", "0024410106@student.dthu.edu.vn"),
        ("0024410107", "Truong My Linh", "0024410107@student.dthu.edu.vn")
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IAppPasswordHasher>();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        if (await userManager.FindByEmailAsync(DefaultAdminEmail) is null)
        {
            var admin = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = DefaultAdminEmail,
                Email = DefaultAdminEmail,
                FullName = "Phong Dao Tao",
                PasswordHash = passwordHasher.Hash(DefaultAdminPassword)
            };
            await userManager.CreateAsync(admin);
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }

        foreach (var (code, fullName, email) in SampleStudents)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
                continue;

            var student = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FullName = fullName,
                StudentCode = code,
                PasswordHash = passwordHasher.Hash(DefaultStudentPassword)
            };
            await userManager.CreateAsync(student);
            await userManager.AddToRoleAsync(student, AppRoles.Student);
        }
    }
}
