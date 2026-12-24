using MealScheme.Api.Http;
using Microsoft.Extensions.Options;

namespace MealScheme.Api.Errors;

/// <summary>Gives every Problem Details body the same fields (ARC-2).</summary>
public sealed class ConfigureProblemDetails : IConfigureOptions<ProblemDetailsOptions>
{
    public void Configure(ProblemDetailsOptions options) => options.CustomizeProblemDetails = Customize;

    private static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var request = context.HttpContext.Request;

        // ASP.NET Core has no default type for some statuses.
        problem.Type ??= "about:blank";
        problem.Instance = request.PathBase.Add(request.Path).ToString();
        // Options are singletons, so the scoped request context has to come from the request itself.
        problem.Extensions["correlationId"] =
            context.HttpContext.RequestServices.GetRequiredService<IRequestContext>().CorrelationId;

        // The framework's own copy of the same id, in another format.
        problem.Extensions.Remove("traceId");
    }
}
