using Microsoft.AspNetCore.Mvc;

namespace MealScheme.Api.Errors;

public static class ProblemDetailsExtensions
{
    extension(ProblemDetails)
    {
        /// <summary>
        /// Explains a rejected request. The texts are fixed, because the messages of framework exceptions name
        /// internal types. Other statuses get the default title of ASP.NET Core.
        /// </summary>
        public static ProblemDetails FromStatusCode(int statusCode)
        {
            var (title, detail) = statusCode switch
            {
                StatusCodes.Status400BadRequest => (
                    "The request is invalid.",
                    "A route value, query parameter or the request body is missing or malformed."),
                StatusCodes.Status413PayloadTooLarge => (
                    "The request body is too large.",
                    "The request body is larger than the server accepts."),
                StatusCodes.Status415UnsupportedMediaType => (
                    "The request body format is not supported.",
                    "Send the request body as JSON, with the Content-Type header set to application/json."),
                _ => ((string?)null, (string?)null),
            };

            return new ProblemDetails { Status = statusCode, Title = title, Detail = detail };
        }
    }
}
