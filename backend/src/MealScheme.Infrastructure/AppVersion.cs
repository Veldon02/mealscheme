using System.Reflection;
using MealScheme.Application.Abstractions;

namespace MealScheme.Infrastructure;

internal sealed class AppVersion : IAppVersion
{
    public string Value { get; } = typeof(AppVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
