using MealScheme.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MealScheme.Api.UnitTests.Errors;

[Trait("Requirement", "ARC-2")]
public class ProblemDetailsExtensionsTests
{
    #region FromStatusCode

    [Theory]
    [InlineData(StatusCodes.Status400BadRequest, "The request is invalid.")]
    [InlineData(StatusCodes.Status413PayloadTooLarge, "The request body is too large.")]
    [InlineData(StatusCodes.Status415UnsupportedMediaType, "The request body format is not supported.")]
    public void FromStatusCode_RejectedRequest_SetsStatusTitleAndDetail(int statusCode, string expectedTitle)
    {
        // Act
        var problem = ProblemDetails.FromStatusCode(statusCode);

        // Assert
        Assert.Equal(statusCode, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }

    [Fact]
    public void FromStatusCode_AnyOtherStatus_LeavesTheTitleToTheFramework()
    {
        // Act
        var problem = ProblemDetails.FromStatusCode(StatusCodes.Status404NotFound);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
        Assert.Null(problem.Title);
    }

    #endregion
}
