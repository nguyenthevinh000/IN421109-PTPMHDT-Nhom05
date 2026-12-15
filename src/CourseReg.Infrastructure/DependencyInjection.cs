using CourseReg.Application.Auth;
using CourseReg.Application.Courses;
using CourseReg.Application.CourseSections;
using CourseReg.Application.Enrollments;
using CourseReg.Application.RegistrationPeriods;
using CourseReg.Application.Stats;
using CourseReg.Application.Students;
using CourseReg.Application.Timetables;
using CourseReg.Domain.Events;
using CourseReg.Domain.Repositories;
using CourseReg.Domain.Rules;
using CourseReg.Infrastructure.Auth;
using CourseReg.Infrastructure.Enrollments;
using CourseReg.Infrastructure.Persistence;
using CourseReg.Infrastructure.Repositories;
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
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IRegistrationPeriodRepository, RegistrationPeriodRepository>();
        services.AddScoped<ICourseSectionRepository, CourseSectionRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IEnrollmentStatsStore, EnrollmentStatsStore>();
        services.AddScoped<ITimetableExportRepository, TimetableExportRepository>();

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
        services.AddScoped<GetCoursesQueryHandler>();
        services.AddScoped<GetCourseByIdQueryHandler>();
        services.AddScoped<CreateCourseCommandHandler>();
        services.AddScoped<UpdateCourseCommandHandler>();
        services.AddScoped<DeleteCourseCommandHandler>();
        services.AddScoped<AddPrerequisiteCommandHandler>();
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
        services.AddScoped<EnrollCommandHandler>();
        services.AddScoped<CancelEnrollmentCommandHandler>();
        services.AddScoped<GetMyEnrollmentsQueryHandler>();
        services.AddScoped<GetSectionEnrollmentsQueryHandler>();
        services.AddScoped<GetEnrollmentQrQueryHandler>();
        services.AddScoped<VerifyEnrollmentQrCommandHandler>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IDomainEventHandler<EnrollmentCancelledEvent>, WaitlistService>();
        services.AddScoped<GetSectionStatsQueryHandler>();
        services.AddScoped<GetCourseStatsQueryHandler>();
        services.AddScoped<TimetableExportService>();

        return services;
    }
}
