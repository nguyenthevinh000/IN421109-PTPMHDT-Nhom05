using CourseReg.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;

namespace CourseReg.API.Security;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string StudentOnly = "StudentOnly";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(AdminOnly, policy => policy.RequireRole(AppRoles.Admin));
        options.AddPolicy(StudentOnly, policy => policy.RequireRole(AppRoles.Student));
    }
}
