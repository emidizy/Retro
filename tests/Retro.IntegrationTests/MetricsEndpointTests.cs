using System.Net;
using NUnit.Framework;
using Retro.WebApi.Authorization;

namespace Retro.IntegrationTests;

public class MetricsEndpointTests
{
    [Test]
    public async Task MetricsEndpoint_WhenApiKeyConfigured_RequiresMatchingHeader()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["Metrics:ApiKey"] = "metrics-test-key"
        };
        using var api = new TestApi(new RetroApiFactory(settings: settings));
        using var missingRequest = new HttpRequestMessage(HttpMethod.Get, "/metrics");
        using var wrongRequest = new HttpRequestMessage(HttpMethod.Get, "/metrics");
        wrongRequest.Headers.Add(MetricsEndpointAuthorization.ApiKeyHeaderName, "wrong-key");
        using var validRequest = new HttpRequestMessage(HttpMethod.Get, "/metrics");
        validRequest.Headers.Add(MetricsEndpointAuthorization.ApiKeyHeaderName, "metrics-test-key");

        // Act
        using var missingResponse = await api.Client.SendAsync(missingRequest);
        using var wrongResponse = await api.Client.SendAsync(wrongRequest);
        using var validResponse = await api.Client.SendAsync(validRequest);
        var content = await validResponse.Content.ReadAsStringAsync();

        // Assert
        Assert.That(missingResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(wrongResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(validResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(content, Does.Contain("retro_http_requests_total"));
    }

}
