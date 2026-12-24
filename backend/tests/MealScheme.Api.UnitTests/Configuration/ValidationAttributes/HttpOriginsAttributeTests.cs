using MealScheme.Api.Configuration.ValidationAttributes;

namespace MealScheme.Api.UnitTests.Configuration.ValidationAttributes;

[Trait("Requirement", "SEC-4")]
public class HttpOriginsAttributeTests
{
    private readonly HttpOriginsAttribute _attribute = new();

    #region IsValid

    [Theory]
    [InlineData("https://app.example.com")]
    [InlineData("http://localhost:5173")]
    public void IsValid_ExactOrigin_ReturnsTrue(string origin)
    {
        // Act
        var isValid = _attribute.IsValid(new[] { origin });

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_EmptyList_ReturnsTrue()
    {
        // Act
        var isValid = _attribute.IsValid(Array.Empty<string>());

        // Assert
        Assert.True(isValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("https://*.example.com")]
    [InlineData("https://app.example.com/")]
    [InlineData("https://app.example.com/path")]
    [InlineData("app.example.com")]
    [InlineData("ftp://app.example.com")]
    public void IsValid_NotAnExactHttpOrigin_ReturnsFalse(string origin)
    {
        // Act
        var isValid = _attribute.IsValid(new[] { origin });

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValid_OneInvalidOriginAmongValidOnes_ReturnsFalse()
    {
        // Arrange
        string[] origins = ["https://app.example.com", "*"];

        // Act
        var isValid = _attribute.IsValid(origins);

        // Assert
        Assert.False(isValid);
    }

    #endregion
}
