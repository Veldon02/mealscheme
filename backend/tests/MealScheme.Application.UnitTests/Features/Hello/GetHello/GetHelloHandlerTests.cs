using MealScheme.Application.Abstractions;
using MealScheme.Application.Features.Hello.GetHello;

namespace MealScheme.Application.UnitTests.Features.Hello.GetHello;

[Trait("Requirement", "ARC-1")]
public class GetHelloHandlerTests
{
    #region HandleAsync

    [Fact]
    public async Task HandleAsync_AppHasVersion_ReturnsGreetingWithThatVersion()
    {
        // Arrange
        var appVersion = Substitute.For<IAppVersion>();
        appVersion.Value.Returns("1.2.3");
        var handler = new GetHelloHandler(appVersion);

        // Act
        var result = await handler.HandleAsync(new GetHelloQuery(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new GetHelloResult("Hello from meal-scheme", "1.2.3"), result);
    }

    #endregion
}
