using MealScheme.Api.Http;
using MealScheme.Api.UnitTests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace MealScheme.Api.UnitTests.Http;

[Trait("Requirement", "ARC-2")]
public class CorrelationIdMiddlewareTests
{
    private readonly IRequestContext _requestContext = Substitute.For<IRequestContext>();
    private readonly StartableResponseFeature _response = new();
    private readonly DefaultHttpContext _context = new();

    public CorrelationIdMiddlewareTests()
    {
        _requestContext.CorrelationId.Returns("abc123");
        _context.Features.Set<IHttpResponseFeature>(_response);
    }

    #region InvokeAsync

    [Fact]
    public async Task InvokeAsync_ResponseStarts_SetsTheCorrelationIdHeader()
    {
        // Arrange
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(_context, _requestContext);
        await _response.StartAsync();

        // Assert
        Assert.Equal("abc123", _context.Response.Headers["X-Correlation-Id"]);
    }

    [Fact]
    public async Task InvokeAsync_HeadersAreClearedDownstream_StillSetsTheCorrelationIdHeader()
    {
        // Arrange
        var middleware = new CorrelationIdMiddleware(ClearHeaders);

        // Act
        await middleware.InvokeAsync(_context, _requestContext);
        await _response.StartAsync();

        // Assert
        Assert.Equal("abc123", _context.Response.Headers["X-Correlation-Id"]);
    }

    [Fact]
    public async Task InvokeAsync_EventIsLoggedDuringTheRequest_AddsTheCorrelationIdToIt()
    {
        // Arrange
        var sink = Substitute.For<ILogEventSink>();
        await using var logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
        var middleware = new CorrelationIdMiddleware(_ =>
        {
            logger.Information("Something happened");
            return Task.CompletedTask;
        });

        // Act
        await middleware.InvokeAsync(_context, _requestContext);

        // Assert
        sink.Received(1).Emit(Arg.Is<LogEvent>(logEvent =>
            logEvent.Properties["CorrelationId"].Equals(new ScalarValue("abc123"))));
    }

    #endregion

    // What the exception handler does before it writes an error response.
    private static Task ClearHeaders(HttpContext context)
    {
        context.Response.Headers.Clear();
        return Task.CompletedTask;
    }
}
