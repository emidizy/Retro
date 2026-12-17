using System.Net;
using NUnit.Framework;

namespace Retro.IntegrationTests;

public class SecurityHeadersTests
{
    [Test]
    public async Task Responses_IncludeSecurityHeaders()
    {
        // Arrange
        using var api = new TestApi();

        // Act
        using var response = await api.Client.GetAsync("/health");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Contains.Item("nosniff"));
        Assert.That(response.Headers.GetValues("X-Frame-Options"), Contains.Item("DENY"));
        Assert.That(response.Headers.GetValues("Referrer-Policy"), Contains.Item("strict-origin-when-cross-origin"));
        var csp = string.Join(' ', response.Headers.GetValues("Content-Security-Policy"));
        Assert.That(csp, Does.Contain("default-src 'self'"));
        Assert.That(csp, Does.Contain("frame-ancestors 'none'"));
        Assert.That(csp, Does.Contain("script-src 'self' https://accounts.google.com"));
    }
}
