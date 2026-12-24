using FluentValidation;
using FluentValidation.Results;
using MealScheme.Api.Errors;
using Microsoft.AspNetCore.Http;

namespace MealScheme.Api.UnitTests.Errors;

[Trait("Requirement", "ARC-2")]
public class HttpValidationProblemDetailsExtensionsTests
{
    #region FromValidationException

    [Fact]
    public void FromValidationException_AnyFailure_SetsStatus400AndTitle()
    {
        // Arrange
        var exception = new ValidationException([new ValidationFailure("Name", "Required.")]);

        // Act
        var problem = HttpValidationProblemDetails.FromValidationException(exception);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("One or more validation errors occurred.", problem.Title);
    }

    [Fact]
    public void FromValidationException_SeveralFailuresOfOneField_GroupsTheirMessages()
    {
        // Arrange
        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "Too long."),
            new ValidationFailure("Name", "Not allowed."),
        ]);

        // Act
        var problem = HttpValidationProblemDetails.FromValidationException(exception);

        // Assert
        var error = Assert.Single(problem.Errors);
        Assert.Equal(["Too long.", "Not allowed."], error.Value);
    }

    [Theory]
    [InlineData("DisplayName", "displayName")]
    [InlineData("Items[0].DishName", "items[0].dishName")]
    [InlineData("", "")]
    public void FromValidationException_PropertyName_BecomesCamelCaseJsonPath(string propertyName, string expected)
    {
        // Arrange
        var exception = new ValidationException([new ValidationFailure(propertyName, "Invalid.")]);

        // Act
        var problem = HttpValidationProblemDetails.FromValidationException(exception);

        // Assert
        Assert.Equal(expected, Assert.Single(problem.Errors).Key);
    }

    #endregion
}
