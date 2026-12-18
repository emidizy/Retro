using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;
using Retro.Application.Identity.Options;
using Retro.Infrastructure.Authentication;

namespace Retro.UnitTests.Authentication;

public class JwtTokenServiceTests
{
    private const string SigningKey = "0123456789012345678901234567890123456789";
    private const string EncryptionKey = "0123456789012345678901234567890123456789";

    [Test]
    public async Task CreateUserToken_ReturnsEncryptedTokenWithIdentityClaims()
    {
        // Arrange
        var service = CreateJwtService();
        var userId = Guid.NewGuid();

        // Act
        var issued = service.CreateUserToken(userId);
        var token = issued.Token;
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, CreateValidationParameters());

        // Assert
        Assert.That(token.Split('.').Length, Is.EqualTo(5));
        Assert.That(token, Does.Not.Contain(userId.ToString()));
        Assert.That(issued.ExpiresAt, Is.GreaterThan(DateTimeOffset.UtcNow).And.LessThan(DateTimeOffset.UtcNow.AddHours(2)));
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, Is.EqualTo(userId.ToString()));
        Assert.That(result.ClaimsIdentity.FindFirst("nameid"), Is.Null);
        Assert.That(result.ClaimsIdentity.FindFirst("email"), Is.Null);
        Assert.That(result.ClaimsIdentity.FindFirst("name"), Is.Null);
    }

    [Test]
    public async Task CreateParticipantToken_ReturnsEncryptedTokenWithParticipantAndOptionalUserClaims()
    {
        // Arrange
        var service = CreateJwtService();
        var participantId = Guid.NewGuid();
        var retrospectiveId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var withUser = service.CreateParticipantToken(participantId, retrospectiveId, userId);
        var anonymous = service.CreateParticipantToken(participantId, retrospectiveId, null);
        var withUserResult = await new JsonWebTokenHandler().ValidateTokenAsync(withUser, CreateValidationParameters());
        var anonymousResult = await new JsonWebTokenHandler().ValidateTokenAsync(anonymous, CreateValidationParameters());

        // Assert
        Assert.That(withUser.Split('.').Length, Is.EqualTo(5));
        Assert.That(anonymous.Split('.').Length, Is.EqualTo(5));
        Assert.That(withUserResult.IsValid, Is.True);
        Assert.That(anonymousResult.IsValid, Is.True);
        Assert.That(withUserResult.ClaimsIdentity.FindFirst(RetroClaimTypes.ParticipantId)?.Value, Is.EqualTo(participantId.ToString()));
        Assert.That(withUserResult.ClaimsIdentity.FindFirst(RetroClaimTypes.RetrospectiveId)?.Value, Is.EqualTo(retrospectiveId.ToString()));
        Assert.That(withUserResult.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, Is.EqualTo(userId.ToString()));
        Assert.That(anonymousResult.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub), Is.Null);
        Assert.That(anonymousResult.ClaimsIdentity.FindFirst(RetroClaimTypes.ParticipantId)?.Value, Is.EqualTo(participantId.ToString()));
    }

    [Test]
    public void InvalidSigningKey_Throws()
    {
        // Arrange
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "retro",
            Audience = "retro-api",
            SigningKey = "short",
            EncryptionKey = EncryptionKey
        }));

        // Act
        Action act = () => service.CreateUserToken(Guid.NewGuid());

        // Assert
        Assert.That(act, Throws.InvalidOperationException);
    }

    [Test]
    public void InvalidEncryptionKey_Throws()
    {
        // Arrange
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "retro",
            Audience = "retro-api",
            SigningKey = SigningKey,
            EncryptionKey = "short"
        }));

        // Act
        Action act = () => service.CreateUserToken(Guid.NewGuid());

        // Assert
        Assert.That(act, Throws.InvalidOperationException);
    }

    private static JwtTokenService CreateJwtService()
        => new(Options.Create(new JwtOptions
        {
            Issuer = "retro",
            Audience = "retro-api",
            SigningKey = SigningKey,
            EncryptionKey = EncryptionKey,
            ClockSkewMinutes = 1,
            ExpiryHours = 1
        }));

    private static TokenValidationParameters CreateValidationParameters()
        => new()
        {
            ValidateIssuer = true,
            ValidIssuer = "retro",
            ValidateAudience = true,
            ValidAudience = "retro-api",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            TokenDecryptionKey = new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(EncryptionKey))),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
}
