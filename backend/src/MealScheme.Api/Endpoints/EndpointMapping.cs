using Scalar.AspNetCore;

namespace MealScheme.Api.Endpoints;

/// <summary>Every endpoint of the app is mapped here, so that a unit test can pin the list (SEC-1).</summary>
public static class EndpointMapping
{
    public static void MapEndpoints(this WebApplication app)
    {
        app.MapHealthEndpoints();
        app.MapHelloEndpoint();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options => options.DisableDefaultFonts());
        }
    }
}
