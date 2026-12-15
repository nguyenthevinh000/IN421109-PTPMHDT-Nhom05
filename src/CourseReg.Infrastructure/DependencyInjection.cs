using CourseReg.Application.Auth;
using CourseReg.Application.Courses;
using CourseReg.Application.Stats;
using CourseReg.Application.Students;
using CourseReg.Infrastructure.Auth;
using CourseReg.Infrastructure.Persistence;
using CourseReg.Infrastructure.Stats;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IAppPasswordHasher = CourseReg.Application.Auth.IPasswordHasher;

namespace CourseReg.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var inMemoryName = configuration["InMemoryDatabaseName"] ?? "coursereg";

        services.AddDbContext<CourseRegDbContext>(options =>
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                options.UseInMemoryDatabase(inMemoryName);
            else
                options.UseNpgsql(connectionString);
        });

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddSingleton<IAppPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<IPasswordHasher<AppUser>, IdentityArgon2Hasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<CourseRegDbContext>();

        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IStudentStore, StudentStore>();
        services.AddScoped<CourseReg.Domain.Repositories.ICourseRepository, CourseRepository>();
        services.AddScoped<IEnrollmentStatsStore, EnrollmentStatsStore>();
        services.AddScoped<RegisterCommandHandler>();
        services.AddScoped<LoginCommandHandler>();
        services.AddScoped<RefreshCommandHandler>();
        services.AddScoped<GetStudentsQueryHandler>();
        services.AddScoped<GetStudentByIdQueryHandler>();
        services.AddScoped<CreateStudentCommandHandler>();
        services.AddScoped<GetCoursesQueryHandler>();
        services.AddScoped<GetCourseByIdQueryHandler>();
        services.AddScoped<CreateCourseCommandHandler>();
        services.AddScoped<UpdateCourseCommandHandler>();
        services.AddScoped<DeleteCourseCommandHandler>();
        services.AddScoped<AddPrerequisiteCommandHandler>();
        services.AddScoped<GetSectionStatsQueryHandler>();
        services.AddScoped<GetCourseStatsQueryHandler>();

        return services;
    }
}
