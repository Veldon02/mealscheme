using MealScheme.Api.Http;
using MealScheme.Api.UnitTests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Hosting;

namespace MealScheme.Api.UnitTests.Http;

[Trait("Requirement", "SEC-7")]
public class SecurityHeadersMiddlewareTests
{
    private const string StrictPolicy = "default-src 'none'; frame-ancestors 'none'";

    private readonly IHostEnvironment _environment = Substitute.For<IHostEnvironment>();
    private readonly StartableResponseFeature _response = new();
    private readonly DefaultHttpContext _context = new();

    public SecurityHeadersMiddlewareTests()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        _context.Features.Set<IHttpResponseFeature>(_response);
    }

    #region InvokeAsync

    [Theory]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("Referrer-Policy", "no-referrer")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Content-Security-Policy", StrictPolicy)]
    public async Task InvokeAsync_ResponseStarts_SetsTheSecurityHeader(string header, string expected)
    {
        // Arrange
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.Equal(expected, _context.Response.Headers[header]);
    }

    [Theory]
    [InlineData("X-Content-Type-Options")]
    [InlineData("Referrer-Policy")]
    [InlineData("X-Frame-Options")]
    [InlineData("Content-Security-Policy")]
    public async Task InvokeAsync_HeadersAreClearedDownstream_StillSetsTheSecurityHeader(string header)
    {
        // Arrange
        var middleware = new SecurityHeadersMiddleware(ClearHeaders, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.Contains(header, _context.Response.Headers);
    }

    [Fact]
    public async Task InvokeAsync_ScalarPageInDevelopment_AllowsItsOwnScripts()
    {
        // Arrange
        _environment.EnvironmentName.Returns(Environments.Development);
        _context.Request.Path = "/scalar";
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.Contains(
            "script-src 'self'",
            _context.Response.Headers.ContentSecurityPolicy.ToString(),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Development", "/api/hello")]
    [InlineData("Production", "/scalar")]
    public async Task InvokeAsync_AnyOtherPageOrEnvironment_KeepsTheStrictPolicy(string environment, string path)
    {
        // Arrange
        _environment.EnvironmentName.Returns(environment);
        _context.Request.Path = path;
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.Equal(StrictPolicy, _context.Response.Headers.ContentSecurityPolicy);
    }

    [Fact]
    [Trait("Requirement", "SEC-4")]
    public async Task InvokeAsync_HttpsInProductionAndHeadersAreClearedDownstream_StillSetsHsts()
    {
        // Arrange
        _context.Request.Scheme = "https";
        var middleware = new SecurityHeadersMiddleware(ClearHeaders, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.Equal("max-age=31536000; includeSubDomains", _context.Response.Headers.StrictTransportSecurity);
    }

    [Theory]
    [Trait("Requirement", "SEC-4")]
    [InlineData("Development", "https")]
    [InlineData("Staging", "https")]
    [InlineData("Production", "http")]
    public async Task InvokeAsync_NotProductionOrNotHttps_SetsNoHsts(string environment, string scheme)
    {
        // Arrange
        _environment.EnvironmentName.Returns(environment);
        _context.Request.Scheme = scheme;
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, _environment);

        // Act
        await middleware.InvokeAsync(_context);
        await _response.StartAsync();

        // Assert
        Assert.DoesNotContain("Strict-Transport-Security", _context.Response.Headers);
    }

    #endregion

    // What the exception handler does before it writes an error response.
    private static Task ClearHeaders(HttpContext context)
    {
        context.Response.Headers.Clear();
        return Task.CompletedTask;
    }
}
