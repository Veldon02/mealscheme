using MealScheme.Api.Configuration;
using MealScheme.Api.Http;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog.Context;
using Serilog.Core;
using Serilog.Events;

namespace MealScheme.Api.UnitTests;

public class DependencyInjectionTests
{
    #region AddPresentation

    [Fact]
    [Trait("Requirement", "SEC-4")]
    public async Task AddPresentation_AllowedOriginIsConfigured_AddsItToTheDefaultCorsPolicy()
    {
        // Arrange
        await using var services = BuildServices("https://app.example.com");

        // Act
        var cors = services.GetRequiredService<IOptions<CorsOptions>>().Value;

        // Assert
        Assert.Equal(["https://app.example.com"], cors.GetPolicy(cors.DefaultPolicyName)!.Origins);
    }

    [Fact]
    [Trait("Requirement", "SEC-4")]
    public async Task AddPresentation_AllowedOriginIsInvalid_RejectsTheCorsSettings()
    {
        // Arrange
        await using var services = BuildServices("https://app.example.com/");
        var settings = services.GetRequiredService<IOptions<CorsSettings>>();

        // Act & Assert
        Assert.Throws<OptionsValidationException>(() => settings.Value);
    }

    [Fact]
    [Trait("Requirement", "ARC-2")]
    public async Task AddPresentation_NotInDevelopment_StillThrowsOnMalformedInput()
    {
        // Arrange
        await using var services = BuildServices("https://app.example.com");

        // Act
        var options = services.GetRequiredService<IOptions<RouteHandlerOptions>>().Value;

        // Assert
        Assert.True(options.ThrowOnBadRequest);
    }

    [Fact]
    public async Task AddPresentation_TwoRequestScopes_GiveEachItsOwnRequestContext()
    {
        // Arrange
        await using var services = BuildServices("https://app.example.com");
        await using var firstScope = services.CreateAsyncScope();
        await using var secondScope = services.CreateAsyncScope();

        // Act
        var first = firstScope.ServiceProvider.GetRequiredService<IRequestContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<IRequestContext>();

        // Assert
        Assert.NotSame(first, second);
    }

    [Fact]
    [Trait("Requirement", "SEC-10")]
    public async Task AddPresentation_LogContextHasTheRequestPath_LogsEventsWithoutIt()
    {
        // Arrange
        var sink = Substitute.For<ILogEventSink>();
        await using var services = BuildServices("https://app.example.com", sink);
        var logger = services.GetRequiredService<Serilog.ILogger>();

        // Act
        using (LogContext.PushProperty("RequestPath", "/api/private"))
        using (LogContext.PushProperty("CorrelationId", "abc123"))
        {
            logger.Information("Something happened");
        }

        // Assert
        sink.Received(1).Emit(Arg.Is<LogEvent>(logEvent =>
            logEvent.Properties.ContainsKey("CorrelationId") && !logEvent.Properties.ContainsKey("RequestPath")));
    }

    #endregion

    private static ServiceProvider BuildServices(string allowedOrigin, ILogEventSink? sink = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Cors:AllowedOrigins:0", allowedOrigin)])
            .Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton(sink ?? Substitute.For<ILogEventSink>())
            .AddPresentation(configuration)
            .BuildServiceProvider();
    }
}
