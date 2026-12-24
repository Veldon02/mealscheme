using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using MealScheme.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MealScheme.Api.UnitTests.Errors;

[Trait("Requirement", "ARC-2")]
public sealed class GlobalExceptionHandlerTests : IDisposable
{
    // The real writer, because the JSON body is what clients depend on.
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddOptions()
        .AddProblemDetails()
        .BuildServiceProvider();
    private readonly ILogger<GlobalExceptionHandler> _logger = Substitute.For<ILogger<GlobalExceptionHandler>>();
    private readonly MemoryStream _responseBody = new();
    private readonly DefaultHttpContext _context;
    private readonly GlobalExceptionHandler _handler;

    public GlobalExceptionHandlerTests()
    {
        _logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
        _context = new DefaultHttpContext { RequestServices = _services };
        _context.Response.Body = _responseBody;
        _handler = new GlobalExceptionHandler(_services.GetRequiredService<IProblemDetailsService>(), _logger);
    }

    public void Dispose()
    {
        _responseBody.Dispose();
        _services.Dispose();
    }

    #region TryHandleAsync

    [Fact]
    public async Task TryHandleAsync_UnhandledException_Returns500ProblemDetailsWithGenericTitle()
    {
        // Arrange
        var exception = new InvalidOperationException("secret detail");

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status500InternalServerError, _context.Response.StatusCode);
        Assert.Equal("application/problem+json", _context.Response.ContentType);
        Assert.Equal("An unexpected error occurred.", ReadBody().GetProperty("title").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledException_DoesNotExposeTheExceptionMessage()
    {
        // Arrange
        var exception = new InvalidOperationException("secret detail");

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("secret detail", ReadBody().GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledException_LogsItOnceAtError()
    {
        // Arrange
        var exception = new InvalidOperationException("boom");

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<Arg.AnyType>(),
            exception,
            Arg.Any<Func<Arg.AnyType, Exception?, string>>());
    }

    [Fact]
    public async Task TryHandleAsync_ValidationException_Returns400WithTheFieldErrors()
    {
        // Arrange
        var exception = new ValidationException([new ValidationFailure("DisplayName", "Too long.")]);

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, _context.Response.StatusCode);
        Assert.Equal("""{"displayName":["Too long."]}""", ReadBody().GetProperty("errors").GetRawText());
    }

    [Theory]
    [InlineData(StatusCodes.Status400BadRequest)]
    [InlineData(StatusCodes.Status413PayloadTooLarge)]
    public async Task TryHandleAsync_BadHttpRequestException_ReturnsItsStatusCode(int statusCode)
    {
        // Arrange
        var exception = new BadHttpRequestException("secret detail", statusCode);

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(statusCode, _context.Response.StatusCode);
        Assert.Equal(statusCode, ReadBody().GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task TryHandleAsync_BadHttpRequestException_ReturnsTitleAndDetail()
    {
        // Arrange
        var exception = new BadHttpRequestException("secret detail");

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        var body = ReadBody();
        Assert.Equal("The request is invalid.", body.GetProperty("title").GetString());
        Assert.Equal(
            "A route value, query parameter or the request body is missing or malformed.",
            body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_BadHttpRequestException_DoesNotExposeTheExceptionMessage()
    {
        // Arrange
        var exception = new BadHttpRequestException("secret detail");

        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("secret detail", ReadBody().GetRawText(), StringComparison.Ordinal);
    }

    public static TheoryData<Exception> ClientErrors =>
    [
        new ValidationException([new ValidationFailure("Name", "Required.")]),
        new BadHttpRequestException("Malformed JSON."),
    ];

    [Theory]
    [MemberData(nameof(ClientErrors), DisableDiscoveryEnumeration = true)]
    public async Task TryHandleAsync_ClientError_LogsNothing(Exception exception)
    {
        // Act
        await _handler.TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

        // Assert
        _logger.DidNotReceive().Log(
            Arg.Any<LogLevel>(),
            Arg.Any<EventId>(),
            Arg.Any<Arg.AnyType>(),
            Arg.Any<Exception?>(),
            Arg.Any<Func<Arg.AnyType, Exception?, string>>());
    }

    #endregion

    private JsonElement ReadBody()
    {
        using var document = JsonDocument.Parse(_responseBody.ToArray());
        return document.RootElement.Clone();
    }
}
