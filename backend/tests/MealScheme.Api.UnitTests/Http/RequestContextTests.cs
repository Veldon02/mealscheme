using System.Diagnostics;
using MealScheme.Api.Http;
using Microsoft.AspNetCore.Http;

namespace MealScheme.Api.UnitTests.Http;

[Trait("Requirement", "ARC-2")]
public class RequestContextTests
{
    private readonly IHttpContextAccessor _accessor = Substitute.For<IHttpContextAccessor>();
    private readonly RequestContext _requestContext;

    public RequestContextTests() => _requestContext = new RequestContext(_accessor);

    #region CorrelationId

    [Fact]
    public void CorrelationId_RequestIsTraced_ReturnsTheTraceId()
    {
        // Arrange
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();

        // Act
        var correlationId = _requestContext.CorrelationId;

        // Assert
        Assert.Equal(activity.TraceId.ToHexString(), correlationId);
    }

    [Fact]
    public void CorrelationId_RequestIsNotTraced_ReturnsTheTraceIdentifier()
    {
        // Arrange
        _accessor.HttpContext.Returns(new DefaultHttpContext { TraceIdentifier = "request-1" });

        // Act
        var correlationId = _requestContext.CorrelationId;

        // Assert
        Assert.Equal("request-1", correlationId);
    }

    [Fact]
    public void CorrelationId_OutsideARequest_ReturnsNull()
    {
        // Arrange
        _accessor.HttpContext.Returns((HttpContext?)null);

        // Act
        var correlationId = _requestContext.CorrelationId;

        // Assert
        Assert.Null(correlationId);
    }

    #endregion
}
