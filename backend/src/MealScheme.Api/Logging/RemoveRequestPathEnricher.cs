using Serilog.Core;
using Serilog.Events;

namespace MealScheme.Api.Logging;

/// <summary>Drops the actual path that ASP.NET Core puts in its log scope (SEC-10).</summary>
public sealed class RemoveRequestPathEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory) =>
        logEvent.RemovePropertyIfPresent("RequestPath");
}
