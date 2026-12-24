using MealScheme.Api.Endpoints;
using MealScheme.Application;
using MealScheme.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace MealScheme.Api.UnitTests.Endpoints;

public class EndpointMappingTests
{
    #region MapEndpoints

    [Fact]
    [Trait("Requirement", "SEC-1")]
    [Trait("Requirement", "ARC-3")]
    public async Task MapEndpoints_ProductionEnvironment_MapsOnlyHealthChecksAndHello()
    {
        // Arrange
        await using var app = BuildApp("Production");

        // Act
        app.MapEndpoints();

        // Assert
        Assert.Equal(["/api/hello", "/health/live", "/health/ready"], GetRoutes(app));
    }

    [Theory]
    [Trait("Requirement", "ARC-3")]
    [InlineData("/openapi/")]
    [InlineData("/scalar")]
    public async Task MapEndpoints_DevelopmentEnvironment_MapsApiDocumentation(string routePrefix)
    {
        // Arrange
        await using var app = BuildApp("Development");

        // Act
        app.MapEndpoints();

        // Assert
        Assert.Contains(GetRoutes(app), route => route.StartsWith(routePrefix, StringComparison.Ordinal));
    }

    #endregion

    private static WebApplication BuildApp(string environment)
    {
        var builder = WebApplication.CreateBuilder([$"--environment={environment}"]);
        builder.Services
            .AddPresentation(builder.Configuration)
            .AddApplication()
            .AddInfrastructure(builder.Configuration);
        return builder.Build();
    }

    // An endpoint without a route pattern still shows up, so it can't slip past the pinned list.
    private static string[] GetRoutes(IEndpointRouteBuilder app) =>
        [.. app.DataSources
            .SelectMany(source => source.Endpoints)
            .Select(endpoint => (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? endpoint.ToString()!)
            .Select(route => "/" + route.TrimStart('/'))
            .Order(StringComparer.Ordinal)];
}
