using MealScheme.Api.Logging;
using Serilog.Core;
using Serilog.Events;
using Serilog.Parsing;

namespace MealScheme.Api.UnitTests.Logging;

[Trait("Requirement", "SEC-10")]
public class RemoveRequestPathEnricherTests
{
    #region Enrich

    [Fact]
    public void Enrich_EventHasTheRequestPath_RemovesOnlyThatProperty()
    {
        // Arrange
        var logEvent = new LogEvent(
            DateTimeOffset.UnixEpoch,
            LogEventLevel.Information,
            exception: null,
            new MessageTemplateParser().Parse("Something happened"),
            [
                new LogEventProperty("RequestPath", new ScalarValue("/api/private")),
                new LogEventProperty("StatusCode", new ScalarValue(200)),
            ]);

        // Act
        new RemoveRequestPathEnricher().Enrich(logEvent, Substitute.For<ILogEventPropertyFactory>());

        // Assert
        Assert.Equal(["StatusCode"], logEvent.Properties.Keys);
    }

    #endregion
}
