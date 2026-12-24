using System.ComponentModel.DataAnnotations;
using MealScheme.Api.Configuration.ValidationAttributes;

namespace MealScheme.Api.Configuration;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    /// <summary>Origins allowed to call the API. Empty means no cross-origin access (SEC-4).</summary>
    [Required]
    [HttpOrigins]
    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];
}
