using MealScheme.Api.Errors;
using MealScheme.Api.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace MealScheme.Api.UnitTests.Errors;

[Trait("Requirement", "ARC-2")]
public sealed class ConfigureProblemDetailsTests : IDisposable
{
    private readonly IRequestContext _requestContext = Substitute.For<IRequestContext>();
    private readonly ProblemDetailsOptions _options = new();
    private readonly ServiceProvider _services;
    private readonly ProblemDetailsContext _context;

    public ConfigureProblemDetailsTests()
    {
        _services = new ServiceCollection().AddSingleton(_requestContext).BuildServiceProvider();
        _context = new ProblemDetailsContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = _services },
        };
    }

    public void Dispose() => _services.Dispose();

    #region Configure

    [Fact]
    public void Configure_RequestHasCorrelationId_AddsItToTheBody()
    {
        // Arrange
        _requestContext.CorrelationId.Returns("abc123");

        // Act
        Customize();

        // Assert
        Assert.Equal("abc123", _context.ProblemDetails.Extensions["correlationId"]);
    }

    [Fact]
    public void Configure_RequestHasQueryString_SetsInstanceToThePathOnly()
    {
        // Arrange
        _context.HttpContext.Request.Path = "/api/things";
        _context.HttpContext.Request.QueryString = new QueryString("?secret=1");

        // Act
        Customize();

        // Assert
        Assert.Equal("/api/things", _context.ProblemDetails.Instance);
    }

    [Fact]
    public void Configure_TypeIsMissing_SetsAboutBlank()
    {
        // Arrange
        _context.ProblemDetails = new ProblemDetails { Type = null };

        // Act
        Customize();

        // Assert
        Assert.Equal("about:blank", _context.ProblemDetails.Type);
    }

    [Fact]
    public void Configure_FrameworkAddedTraceId_RemovesTheDuplicate()
    {
        // Arrange
        _context.ProblemDetails.Extensions["traceId"] = "00-abc123-01";

        // Act
        Customize();

        // Assert
        Assert.DoesNotContain("traceId", _context.ProblemDetails.Extensions);
    }

    #endregion

    private void Customize()
    {
        new ConfigureProblemDetails().Configure(_options);
        _options.CustomizeProblemDetails!(_context);
    }
}
