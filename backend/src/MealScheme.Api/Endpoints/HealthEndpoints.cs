using MealScheme.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace MealScheme.Api.Endpoints;

internal static class HealthEndpoints
{
    // Health checks answer any method unless told otherwise.
    private static readonly HttpMethodMetadata ReadOnlyMethods = new([HttpMethods.Get, HttpMethods.Head]);

    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Platform probes use this one. It checks no dependencies.
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .WithMetadata(ReadOnlyMethods);

        // Never a platform probe: polling it would keep Neon awake and use up its free compute.
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
        }).WithMetadata(ReadOnlyMethods);
    }
}
