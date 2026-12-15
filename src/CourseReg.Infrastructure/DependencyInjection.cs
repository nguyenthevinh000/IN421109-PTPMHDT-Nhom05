using CourseReg.Application.Auth;
using CourseReg.Application.CourseSections;
using CourseReg.Application.RegistrationPeriods;
using CourseReg.Application.Students;
using CourseReg.Infrastructure.Auth;
using CourseReg.Infrastructure.Persistence;
using CourseReg.Domain.Repositories;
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
        services.AddScoped<IRegistrationPeriodRepository, RegistrationPeriodRepository>();
        services.AddScoped<ICourseSectionRepository, CourseSectionRepository>();
        services.AddScoped<RegisterCommandHandler>();
        services.AddScoped<LoginCommandHandler>();
        services.AddScoped<RefreshCommandHandler>();
        services.AddScoped<GetStudentsQueryHandler>();
        services.AddScoped<GetStudentByIdQueryHandler>();
        services.AddScoped<CreateStudentCommandHandler>();
        services.AddScoped<GetRegistrationPeriodsQueryHandler>();
        services.AddScoped<GetRegistrationPeriodByIdQueryHandler>();
        services.AddScoped<CreateRegistrationPeriodCommandHandler>();
        services.AddScoped<UpdateRegistrationPeriodCommandHandler>();
        services.AddScoped<DeleteRegistrationPeriodCommandHandler>();
        services.AddScoped<GetCourseSectionsQueryHandler>();
        services.AddScoped<GetCourseSectionByIdQueryHandler>();
        services.AddScoped<CreateCourseSectionCommandHandler>();
        services.AddScoped<UpdateCourseSectionCommandHandler>();
        services.AddScoped<DeleteCourseSectionCommandHandler>();

        return services;
    }
}
