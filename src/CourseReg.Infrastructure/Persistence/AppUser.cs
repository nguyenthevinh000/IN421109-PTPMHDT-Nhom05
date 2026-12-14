using Microsoft.AspNetCore.Identity;

namespace CourseReg.Infrastructure.Persistence;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
}

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Student = "Student";
}
