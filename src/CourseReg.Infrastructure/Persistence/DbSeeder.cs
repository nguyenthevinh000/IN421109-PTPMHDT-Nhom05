using CourseReg.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

    private static readonly (string Code, string Name, int Credits)[] SampleCourses =
    [
        ("IN4201", "Nhập môn lập trình", 3),
        ("IN4202", "Cấu trúc dữ liệu và giải thuật", 3),
        ("IN4211", "Phát triển phần mềm hướng đối tượng", 3),
        ("IN4212", "Hệ quản trị cơ sở dữ liệu", 3),
        ("IN4213", "Công nghệ phần mềm", 3),
        ("IN4214", "Phát triển ứng dụng Web", 3)
    ];

    private static readonly (string CourseCode, string PrerequisiteCode)[] SamplePrerequisites =
    [
        ("IN4202", "IN4201"),
        ("IN4211", "IN4201"),
        ("IN4212", "IN4201"),
        ("IN4213", "IN4211"),
        ("IN4214", "IN4211"),
        ("IN4214", "IN4212")
    ];

    private static readonly (string PeriodName, string CourseCode, string Code, string Lecturer, int Capacity,
        DayOfWeek Day, int StartPeriod, int EndPeriod, string Room)[] SampleSections =
    [
        ("HK1 2026-2027", "IN4201", "IN4201-01", "Nguyen Van An", 60, DayOfWeek.Monday, 1, 3, "B1.101"),
        ("HK1 2026-2027", "IN4202", "IN4202-01", "Tran Thi Binh", 50, DayOfWeek.Tuesday, 4, 6, "B1.203"),
        ("HK1 2026-2027", "IN4211", "IN4211-01", "Le Minh Duc", 45, DayOfWeek.Wednesday, 7, 9, "C1.204"),
        ("HK1 2026-2027", "IN4212", "IN4212-01", "Pham Thu Ha", 50, DayOfWeek.Thursday, 1, 3, "C2.101"),
        ("HK1 2026-2027", "IN4213", "IN4213-01", "Vo Hoang Nam", 40, DayOfWeek.Friday, 4, 6, "A2.302"),
        ("HK1 2026-2027", "IN4214", "IN4214-01", "Dang Ngoc Tram", 40, DayOfWeek.Monday, 7, 9, "A2.304"),
        ("HK2 2026-2027", "IN4211", "IN4211-02", "Nguyen Van An", 45, DayOfWeek.Tuesday, 1, 3, "C1.204"),
        ("HK2 2026-2027", "IN4214", "IN4214-02", "Le Minh Duc", 40, DayOfWeek.Thursday, 4, 6, "A2.304")
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IAppPasswordHasher>();
        var db = scope.ServiceProvider.GetRequiredService<CourseRegDbContext>();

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

        await SeedAcademicDataAsync(db);
    }

    private static async Task SeedAcademicDataAsync(CourseRegDbContext db)
    {
        var courses = await db.Courses.Include(course => course.Prerequisites).ToListAsync();
        var coursesByCode = courses.ToDictionary(course => course.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var (code, name, credits) in SampleCourses)
        {
            if (coursesByCode.TryGetValue(code, out var existing))
            {
                if (!string.Equals(existing.Name, name, StringComparison.Ordinal))
                    existing.Update(code, name, credits);
                continue;
            }

            var course = Course.Create(code, name, credits);
            coursesByCode.Add(course.Code, course);
            await db.Courses.AddAsync(course);
        }

        await db.SaveChangesAsync();

        foreach (var (courseCode, prerequisiteCode) in SamplePrerequisites)
        {
            var course = coursesByCode[courseCode];
            var prerequisiteId = coursesByCode[prerequisiteCode].Id;
            if (!course.Prerequisites.Any(prerequisite => prerequisite.PrerequisiteCourseId == prerequisiteId))
                course.AddPrerequisite(prerequisiteId);
        }

        var periods = await db.RegistrationPeriods.ToListAsync();
        var periodsByName = periods.ToDictionary(period => period.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, startsAt, endsAt) in new[]
                 {
                     ("HK1 2026-2027", new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
                         new DateTime(2026, 12, 31, 23, 59, 0, DateTimeKind.Utc)),
                     ("HK2 2026-2027", new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                         new DateTime(2027, 5, 31, 23, 59, 0, DateTimeKind.Utc))
                 })
        {
            if (periodsByName.ContainsKey(name))
                continue;

            var period = RegistrationPeriod.Create(name, startsAt, endsAt);
            periodsByName.Add(period.Name, period);
            await db.RegistrationPeriods.AddAsync(period);
        }

        await db.SaveChangesAsync();

        var existingSectionCodes = await db.CourseSections
            .Select(section => section.Code)
            .ToHashSetAsync();
        foreach (var sectionData in SampleSections)
        {
            if (existingSectionCodes.Contains(sectionData.Code))
                continue;

            var section = CourseSection.Create(
                coursesByCode[sectionData.CourseCode].Id,
                periodsByName[sectionData.PeriodName].Id,
                sectionData.Code,
                sectionData.Lecturer,
                sectionData.Capacity);
            section.AddSlot(ScheduleSlot.Create(
                sectionData.Day,
                sectionData.StartPeriod,
                sectionData.EndPeriod,
                sectionData.Room));
            await db.CourseSections.AddAsync(section);
        }

        await db.SaveChangesAsync();
    }
}
