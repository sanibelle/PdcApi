using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pdc.Domain.Interfaces.Repositories;
using Pdc.Domain.Models.Common;
using Pdc.Domain.Models.MinisterialSpecification;
using Pdc.Domain.Models.Versioning;
using Pdc.Infrastructure.Data;
using Pdc.Infrastructure.Entities.CourseFramework;
using Pdc.Infrastructure.Entities.MinisterialSpecification;
using Pdc.Infrastructure.Identity;
using Pdc.Infrastructure.Interfaces;
using Pdc.Infrastructure.Mappings;
using Pdc.Infrastructure.Repositories;

namespace Pdc.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
       this IServiceCollection services,
       IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connectionString) && connectionString.Contains("mode=memory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<SqliteConnection>(_ =>
            {
                SqliteConnection keepAlive = new(connectionString);
                keepAlive.Open();
                return keepAlive;
            });
            services.AddDbContext<AppDbContext>((sp, options) =>
            {
                _ = sp.GetRequiredService<SqliteConnection>(); // ensure the keep-alive is open before any scoped connection
                options.UseLazyLoadingProxies()
                    .UseSqlite(connectionString)
                    .EnableSensitiveDataLogging();
            });
        }
        else if (!string.IsNullOrEmpty(connectionString))
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseLazyLoadingProxies()
                .EnableDetailedErrors()
                .UseNpgsql(
                    connectionString,
                    b => b.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
                );
        }

        // Register Repositories
        services.AddScoped<IProgramOfStudyRepository, ProgramOfStudyRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICompetencyRepository, CompetencyRepository>();
        services.AddScoped<IComplementaryInformationRepository, ComplementaryInformationRepository>();
        services.AddScoped<IChangeRecordRepository, ChangeRecordRepository>();
        services.AddScoped<IChangeableRepository, ChangeableRepository>();
        services.AddScoped<IChangeDetailsRepository, ChangeDetailsRepository>();
        services.AddScoped<ICourseFrameworkRepository, CourseFrameworkRepository>();
        services.AddScoped<ICourseFrameworkCompetencyRepository, CourseFrameworkCompetencyRepository>();

        //ChangeTracker
        //                                     Domain,                 ParentEntity,              ChildEntity
        services.AddKeyedScoped<IChangeApplier<RealisationContext, CompetencyEntity, RealisationContextEntity>, UntrackedRealisationContextChangeApplier>("untracked");
        services.AddKeyedScoped<IChangeApplier<MinisterialCompetencyElement, CompetencyEntity, CompetencyElementEntity>, UntrackedCompetencyElementChangeApplier>("untracked");
        services.AddKeyedScoped<IChangeApplier<PerformanceCriteria, CompetencyElementEntity, PerformanceCriteriaEntity>, UntrackedPerformanceCriteriaChangeApplier>("untracked");
        services.AddKeyedScoped<IChangeApplier<Changeable, CourseFrameworkEntity, CourseFrameworkChangeableEntity>, UntrackedCourseFrameworkChangeableChangeApplier>("untracked");
        services.AddKeyedScoped<IChangeApplier<RealisationContext, CompetencyEntity, RealisationContextEntity>, TrackedRealisationContextChangeApplier>("tracked");
        services.AddKeyedScoped<IChangeApplier<MinisterialCompetencyElement, CompetencyEntity, CompetencyElementEntity>, TrackedCompetencyElementChangeApplier>("tracked");
        services.AddKeyedScoped<IChangeApplier<PerformanceCriteria, CompetencyElementEntity, PerformanceCriteriaEntity>, TrackedPerformanceCriteriaChangeApplier>("tracked");
        services.AddKeyedScoped<IChangeApplier<Changeable, CourseFrameworkEntity, CourseFrameworkChangeableEntity>, TrackedCourseFrameworkChangeableChangeApplier>("tracked");

        // Mapper
        services.AddAutoMapper((serviceProvider, automapper) =>
        {
        }, typeof(MappingProfile));
        services.AddScoped<IAuthService, IdentityAuthService>();

        return services;
    }
}