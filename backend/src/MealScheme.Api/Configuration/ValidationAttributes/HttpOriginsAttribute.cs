using System.ComponentModel.DataAnnotations;

namespace MealScheme.Api.Configuration.ValidationAttributes;

/// <summary>
/// Every item must be an exact origin, such as https://app.example.com. A wildcard would open the API to any
/// site, and an origin with a path or a trailing slash never matches what browsers send.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class HttpOriginsAttribute : ValidationAttribute
{
    public HttpOriginsAttribute()
        : base("{0} must contain only exact http(s) origins, such as https://app.example.com.")
    {
    }

    // A missing list is for [Required] to report.
    public override bool IsValid(object? value) =>
        value is null || (value is IEnumerable<string?> origins && origins.All(IsOrigin));

    private static bool IsOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !uri.Host.Contains('*', StringComparison.Ordinal)
        && string.Equals(uri.GetLeftPart(UriPartial.Authority), value, StringComparison.OrdinalIgnoreCase);
}
