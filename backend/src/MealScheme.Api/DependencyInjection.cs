using Azure.Monitor.OpenTelemetry.AspNetCore;
using MealScheme.Api.Configuration;
using MealScheme.Api.Errors;
using MealScheme.Api.Http;
using MealScheme.Api.Logging;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Npgsql;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace MealScheme.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestContext, RequestContext>();

        // Registered in every environment, because the build generates the document as Production.
        services.AddOpenApi();

        return services
            .AddErrorHandling()
            .AddHstsPolicy()
            .AddCorsPolicy()
            .AddLogs(configuration)
            .AddApplicationInsights(configuration);
    }

    private static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.ConfigureOptions<ConfigureProblemDetails>();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // By default only Development throws for malformed input. Elsewhere the client would get an empty 400 (ARC-2).
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    private static IServiceCollection AddHstsPolicy(this IServiceCollection services)
    {
        services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        });

        return services;
    }

    private static IServiceCollection AddCorsPolicy(this IServiceCollection services)
    {
        services.AddSettings<CorsSettings>(CorsSettings.SectionName);
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IOptions<CorsSettings>>((cors, settings) =>
            cors.AddDefaultPolicy(policy => policy
                .WithOrigins([.. settings.Value.AllowedOrigins])
                .AllowAnyHeader()
                .AllowAnyMethod()));

        return services;
    }

    private static IServiceCollection AddLogs(this IServiceCollection services, IConfiguration configuration)
    {
        // Serilog owns the console. Other providers (Application Insights) get events through writeToProviders.
        services.AddLogging(logging => logging.ClearProviders());
        services.AddSingleton<ILogEventEnricher, RemoveRequestPathEnricher>();
        services.AddSerilog(
            (provider, logger) => logger
                .ReadFrom.Configuration(configuration)
                // Carries the correlation id, but also the request path. Must come before the services, whose
                // RemoveRequestPathEnricher takes the path out again (SEC-10).
                .Enrich.FromLogContext()
                .ReadFrom.Services(provider)
                // Logs the query string at Information. Fixed here so that no log level setting can turn it on (SEC-10).
                .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", LogEventLevel.Warning),
            writeToProviders: true);

        return services;
    }

    private static IServiceCollection AddApplicationInsights(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Read here and not through options, because it decides what gets registered.
        var connectionString = configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddOpenTelemetry()
                .UseAzureMonitor(options => options.ConnectionString = connectionString)
                .WithTracing(tracing => tracing.AddNpgsql());
        }

        return services;
    }

    /// <summary>Binds a settings class to its section. Invalid values stop the app from starting.</summary>
    private static void AddSettings<TSettings>(this IServiceCollection services, string sectionName)
        where TSettings : class =>
        services.AddOptions<TSettings>()
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
}
