using System.Net;
using NUnit.Framework;
using Retro.Application.Identity.Dtos;
using Retro.WebApi.RateLimiting;

namespace Retro.IntegrationTests;

public class RateLimitingTests
{
    [Test]
    public async Task AuthEndpoint_WhenLimitExceeded_ReturnsTooManyRequests()
    {
        // Arrange
        using var api = new TestApi();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var i = 0; i <= RateLimitPolicies.AuthPermitLimit; i++)
        {
            var response = await api.SendAsync<AuthResponse>(
                HttpMethod.Post,
                "/api/auth/google",
                new GoogleSignInRequest { IdToken = string.Empty },
                null);
            statuses.Add(response.Status);
        }

        // Assert
        Assert.That(statuses.Take(RateLimitPolicies.AuthPermitLimit), Is.All.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(statuses.Last(), Is.EqualTo(HttpStatusCode.TooManyRequests));
    }
}
