namespace MealScheme.Api.Http;

/// <summary>Security headers on every response, errors included (SEC-4, SEC-7).</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    private const string ApiPolicy = "default-src 'none'; frame-ancestors 'none'";

    // Scalar runs inline scripts and styles, and calls the API from the page.
    private const string ScalarPolicy =
        "default-src 'none'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; font-src 'self' data:; connect-src 'self'; frame-ancestors 'none'";

    private const string HstsPolicy = "max-age=31536000; includeSubDomains";

    public Task InvokeAsync(HttpContext context)
    {
        var policy = environment.IsDevelopment() && context.Request.Path.StartsWithSegments("/scalar")
            ? ScalarPolicy
            : ApiPolicy;

        var sendHsts = environment.IsProduction() && context.Request.IsHttps;

        // On starting, because the exception handler clears headers that were set earlier. That is also why
        // UseHsts() isn't used: error responses would lose its header.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            headers.XFrameOptions = "DENY";
            headers.ContentSecurityPolicy = policy;
            if (sendHsts)
            {
                headers.StrictTransportSecurity = HstsPolicy;
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}
