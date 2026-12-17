using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using Retro.WebApi.Authorization;

namespace Retro.UnitTests.Authorization;

public class MetricsEndpointAuthorizationTests
{
    [Test]
    public void IsEndpointEnabled_AllowsDevelopmentAndTestingWithoutKey()
    {
        // Arrange
        // Act
        var development = MetricsEndpointAuthorization.IsEndpointEnabled(null, "Development");
        var testing = MetricsEndpointAuthorization.IsEndpointEnabled("", "Testing");
        var production = MetricsEndpointAuthorization.IsEndpointEnabled(null, "Production");

        // Assert
        Assert.That(development, Is.True);
        Assert.That(testing, Is.True);
        Assert.That(production, Is.False);
    }

    [Test]
    public void IsEndpointEnabled_AllowsProductionWhenApiKeyConfigured()
    {
        // Arrange
        // Act
        var result = MetricsEndpointAuthorization.IsEndpointEnabled("secret-key", "Production");

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public void HasValidApiKey_ReturnsTrueOnlyForMatchingHeader()
    {
        // Arrange
        var missing = new DefaultHttpContext();
        var wrong = new DefaultHttpContext();
        wrong.Request.Headers[MetricsEndpointAuthorization.ApiKeyHeaderName] = "wrong-key";
        var valid = new DefaultHttpContext();
        valid.Request.Headers[MetricsEndpointAuthorization.ApiKeyHeaderName] = "secret-key";

        // Act
        var missingResult = MetricsEndpointAuthorization.HasValidApiKey(missing.Request, "secret-key");
        var wrongResult = MetricsEndpointAuthorization.HasValidApiKey(wrong.Request, "secret-key");
        var validResult = MetricsEndpointAuthorization.HasValidApiKey(valid.Request, "secret-key");

        // Assert
        Assert.That(missingResult, Is.False);
        Assert.That(wrongResult, Is.False);
        Assert.That(validResult, Is.True);
    }
}
