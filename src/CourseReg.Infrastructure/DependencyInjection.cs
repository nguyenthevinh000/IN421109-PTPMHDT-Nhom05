using CourseReg.Application.Auth;
using CourseReg.Application.Enrollments;
using CourseReg.Application.Students;
using CourseReg.Domain.Events;
using CourseReg.Domain.Repositories;
using CourseReg.Domain.Rules;
using CourseReg.Infrastructure.Auth;
using CourseReg.Infrastructure.Enrollments;
using CourseReg.Infrastructure.Persistence;
using CourseReg.Infrastructure.Repositories;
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
        services.Configure<QrSettings>(configuration.GetSection(QrSettings.SectionName));

        services.AddSingleton<IAppPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<IPasswordHasher<AppUser>, IdentityArgon2Hasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IQrTokenService, QrTokenService>();

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<CourseRegDbContext>();

        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IStudentStore, StudentStore>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddSingleton<IEnrollmentRule, RegistrationPeriodOpenRule>();
        services.AddSingleton<IEnrollmentRule, SectionCapacityRule>();
        services.AddSingleton<IEnrollmentRule, ScheduleConflictRule>();
        services.AddSingleton<IEnrollmentRule, PrerequisiteRule>();
        services.AddSingleton<IEnrollmentRule, DuplicateCourseRule>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<RegisterCommandHandler>();
        services.AddScoped<LoginCommandHandler>();
        services.AddScoped<RefreshCommandHandler>();
        services.AddScoped<GetStudentsQueryHandler>();
        services.AddScoped<GetStudentByIdQueryHandler>();
        services.AddScoped<CreateStudentCommandHandler>();
        services.AddScoped<EnrollCommandHandler>();
        services.AddScoped<CancelEnrollmentCommandHandler>();
        services.AddScoped<GetMyEnrollmentsQueryHandler>();
        services.AddScoped<GetSectionEnrollmentsQueryHandler>();
        services.AddScoped<GetEnrollmentQrQueryHandler>();
        services.AddScoped<VerifyEnrollmentQrCommandHandler>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IDomainEventHandler<EnrollmentCancelledEvent>, WaitlistService>();

        return services;
    }
}
