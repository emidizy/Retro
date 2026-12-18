using System.Net;
using NUnit.Framework;
using Retro.Application.Identity.Dtos;

namespace Retro.IntegrationTests;

public class AccountClosureIntegrationTests
{
    [Test]
    public async Task CloseAccount_SignsOutAndBlocksFutureSignIn()
    {
        // Arrange
        using var api = new TestApi();
        var auth = await api.SignInAsync("closure@test.local", "Closure User");

        // Act
        var closed = await api.SendAsync<bool>(HttpMethod.Post, "/api/me/close", null, auth.Token);
        var meWithOldToken = await api.SendAsync<UserProfileDto>(HttpMethod.Get, "/api/me", null, auth.Token);
        var signInAgain = await api.SendAsync<AuthResponse>(
            HttpMethod.Post,
            "/api/auth/dev",
            new DevSignInRequest { Email = "closure@test.local", DisplayName = "Closure User" },
            null);
        var config = await api.SendAsync<AuthConfigResponse>(HttpMethod.Get, "/api/auth/config", null, null);

        // Assert
        Assert.That(closed.Status, Is.EqualTo(HttpStatusCode.OK), closed.Body?.Message);
        Assert.That(closed.Body!.Data, Is.True);
        Assert.That(meWithOldToken.Status, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(signInAgain.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(signInAgain.Body?.Message, Does.Contain("closed"));
        Assert.That(config.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(config.Body!.Data!.SupportEmail, Is.EqualTo("support@retro.local"));
        Assert.That(config.Body.Data.AccountRetentionDays, Is.EqualTo(90));
    }

    [Test]
    public async Task AuthConfig_ReturnsConfiguredRetentionDays()
    {
        // Arrange
        var settings = new Dictionary<string, string?>
        {
            ["AccountRetention:ClosedAccountRetentionDays"] = "30"
        };
        using var api = new TestApi(new RetroApiFactory(settings: settings));

        // Act
        var config = await api.SendAsync<AuthConfigResponse>(HttpMethod.Get, "/api/auth/config", null, null);

        // Assert
        Assert.That(config.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(config.Body!.Data!.AccountRetentionDays, Is.EqualTo(30));
    }
}
