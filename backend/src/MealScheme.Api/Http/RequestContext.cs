using System.Diagnostics;

namespace MealScheme.Api.Http;

public sealed class RequestContext(IHttpContextAccessor httpContextAccessor) : IRequestContext
{
    public string? CorrelationId =>
        Activity.Current?.TraceId.ToHexString() ?? httpContextAccessor.HttpContext?.TraceIdentifier;
}
