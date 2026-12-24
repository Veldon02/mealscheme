namespace MealScheme.Api.Http;

/// <summary>What the app knows about the current request. The place for further request or session data.</summary>
public interface IRequestContext
{
    /// <summary>The W3C trace id, which follows an incoming traceparent (ARC-2). Null outside a request.</summary>
    string? CorrelationId { get; }
}
