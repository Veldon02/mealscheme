using MealScheme.Application.Abstractions;
using MealScheme.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MealScheme.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // A missing connection string must not fail here: the build starts the app without one to write
        // the OpenAPI document. It shows up as 503 from /health/ready instead.
        var connectionString = configuration.GetConnectionString("MealScheme");

        services.AddDbContext<MealSchemeDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddHealthChecks()
            .AddDbContextCheck<MealSchemeDbContext>("database", tags: [HealthCheckTags.Ready]);

        services.AddSingleton<IAppVersion, AppVersion>();
        return services;
    }
}
