using Microsoft.AspNetCore.Diagnostics;
using Serilog.AspNetCore;
using Serilog.Events;

namespace MealScheme.Api.Logging;

/// <summary>
/// Logs method, route pattern, status and time. Never the actual path, query string, headers or body (SEC-10).
/// </summary>
internal static class RequestLogging
{
    public static void Configure(RequestLoggingOptions options)
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RoutePattern} responded {StatusCode} in {Elapsed:0.0000} ms";

        // Replaces Serilog's default properties, which include the actual path.
        options.GetMessageTemplateProperties = (context, _, elapsedMs, statusCode) =>
        [
            new LogEventProperty("RequestMethod", new ScalarValue(context.Request.Method)),
            new LogEventProperty("RoutePattern", new ScalarValue(GetRoutePattern(context))),
            new LogEventProperty("StatusCode", new ScalarValue(statusCode)),
            new LogEventProperty("Elapsed", new ScalarValue(elapsedMs)),
        ];
    }

    private static string GetRoutePattern(HttpContext context)
    {
        // The exception handler clears the endpoint and keeps it in its feature.
        var endpoint = context.GetEndpoint() ?? context.Features.Get<IExceptionHandlerFeature>()?.Endpoint;
        return (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? "(no route)";
    }
}
