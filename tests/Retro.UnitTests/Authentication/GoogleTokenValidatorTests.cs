using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Identity.Options;
using Retro.Infrastructure.Authentication;

namespace Retro.UnitTests.Authentication;

public class GoogleTokenValidatorTests
{
    [Test]
    public async Task UnconfiguredClient_ReturnsFailure()
    {
        // Arrange
        var validator = new GoogleTokenValidator(
            Options.Create(new GoogleAuthOptions()),
            NullLogger<GoogleTokenValidator>.Instance);

        // Act
        var result = await validator.ValidateAsync("token");

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Message, Is.EqualTo("Google sign-in is not configured."));
    }
}
