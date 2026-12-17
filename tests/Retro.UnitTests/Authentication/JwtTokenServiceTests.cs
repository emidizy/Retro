using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Identity.Options;
using Retro.Infrastructure.Authentication;

namespace Retro.UnitTests.Authentication;

public class JwtTokenServiceTests
{
    private const string SigningKey = "0123456789012345678901234567890123456789";

    [Test]
    public void CreateUserToken_IncludesIdentityClaims()
    {
        // Arrange
        var service = CreateJwtService();
        var userId = Guid.NewGuid();

        // Act
        var token = service.CreateUserToken(userId, "user@test.local", "Test User");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert
        Assert.That(jwt.Issuer, Is.EqualTo("retro"));
        Assert.That(jwt.Audiences, Contains.Item("retro-api"));
        Assert.That(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value, Is.EqualTo(userId.ToString()));
        Assert.That(jwt.Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value, Is.EqualTo(userId.ToString()));
        Assert.That(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value, Is.EqualTo("user@test.local"));
        Assert.That(jwt.Claims.Single(c => c.Type == ClaimTypes.Name).Value, Is.EqualTo("Test User"));
        Assert.That(jwt.ValidTo, Is.GreaterThan(DateTime.UtcNow));
    }

    [Test]
    public void CreateParticipantToken_IncludesParticipantAndOptionalUserClaims()
    {
        // Arrange
        var service = CreateJwtService();
        var participantId = Guid.NewGuid();
        var retrospectiveId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var withUser = service.CreateParticipantToken(participantId, retrospectiveId, userId);
        var anonymous = service.CreateParticipantToken(participantId, retrospectiveId, null);
        var withUserJwt = new JwtSecurityTokenHandler().ReadJwtToken(withUser);
        var anonymousJwt = new JwtSecurityTokenHandler().ReadJwtToken(anonymous);

        // Assert
        Assert.That(withUserJwt.Claims.Single(c => c.Type == RetroClaimTypes.ParticipantId).Value, Is.EqualTo(participantId.ToString()));
        Assert.That(withUserJwt.Claims.Single(c => c.Type == RetroClaimTypes.RetrospectiveId).Value, Is.EqualTo(retrospectiveId.ToString()));
        Assert.That(withUserJwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value, Is.EqualTo(userId.ToString()));
        Assert.That(anonymousJwt.Claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub), Is.False);
        Assert.That(anonymousJwt.Claims.Any(c => c.Type == RetroClaimTypes.ParticipantId), Is.True);
    }

    [Test]
    public void InvalidSigningKey_Throws()
    {
        // Arrange
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "retro",
            Audience = "retro-api",
            SigningKey = "short"
        }));

        // Act
        Action act = () => service.CreateUserToken(Guid.NewGuid(), "user@test.local", "Test User");

        // Assert
        Assert.That(act, Throws.InvalidOperationException);
    }

    private static JwtTokenService CreateJwtService()
        => new(Options.Create(new JwtOptions
        {
            Issuer = "retro",
            Audience = "retro-api",
            SigningKey = SigningKey,
            ClockSkewMinutes = 1,
            ExpiryHours = 1
        }));
}
