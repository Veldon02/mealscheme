using System.Text.Json;
using FluentValidation;

namespace MealScheme.Api.Errors;

public static class HttpValidationProblemDetailsExtensions
{
    extension(HttpValidationProblemDetails)
    {
        /// <summary>Lists each invalid field and its messages, with field names as they appear in the JSON.</summary>
        public static HttpValidationProblemDetails FromValidationException(ValidationException exception)
        {
            var errors = exception.Errors
                .GroupBy(failure => ToJsonPath(failure.PropertyName), failure => failure.ErrorMessage)
                .ToDictionary(group => group.Key, group => group.ToArray());

            return new HttpValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
            };
        }
    }

    // "Items[0].DishName" -> "items[0].dishName". The name is empty for a rule on the whole object.
    private static string ToJsonPath(string? propertyName) =>
        string.Join('.', (propertyName ?? "").Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
