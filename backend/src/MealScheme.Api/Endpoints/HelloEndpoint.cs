using MealScheme.Application.Abstractions;
using MealScheme.Application.Features.Hello.GetHello;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MealScheme.Api.Endpoints;

/// <summary>Anonymous in phase 1 only and deleted in phase 2 (SEC-1).</summary>
internal static class HelloEndpoint
{
    public static void MapHelloEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/hello", GetHelloAsync)
            .WithName("GetHello")
            .WithTags("Hello");

    private static async Task<Ok<GetHelloResult>> GetHelloAsync(
        IQueryHandler<GetHelloQuery, GetHelloResult> handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new GetHelloQuery(), cancellationToken));
}
