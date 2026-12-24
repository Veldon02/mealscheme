using MealScheme.Application.Abstractions;

namespace MealScheme.Application.Features.Hello.GetHello;

/// <summary>Phase 1 only: deleted in phase 2 together with its endpoint (SEC-1).</summary>
public sealed class GetHelloHandler(IAppVersion appVersion) : IQueryHandler<GetHelloQuery, GetHelloResult>
{
    public Task<GetHelloResult> HandleAsync(GetHelloQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new GetHelloResult("Hello from meal-scheme", appVersion.Value));
}
