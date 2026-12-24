using Serilog.Context;

namespace MealScheme.Api.Http;

/// <summary>Puts the correlation id on the response and on every log event of the request (ARC-2).</summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    // The request context is scoped, and middleware is created once, so it can't come through the constructor.
    public async Task InvokeAsync(HttpContext context, IRequestContext requestContext)
    {
        var correlationId = requestContext.CorrelationId;

        // On starting, because the exception handler clears headers that were set earlier.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
