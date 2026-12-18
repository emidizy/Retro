using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Options;

namespace Retro.Infrastructure.Authentication;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;

    public IssuedToken CreateUserToken(Guid userId)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            [JwtRegisteredClaimNames.Sub] = userId.ToString()
        };

        return WriteToken(claims);
    }

    public string CreateParticipantToken(Guid participantId, Guid retrospectiveId, Guid? userId)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            [RetroClaimTypes.ParticipantId] = participantId.ToString(),
            [RetroClaimTypes.RetrospectiveId] = retrospectiveId.ToString()
        };

        if (userId.HasValue)
        {
            claims[JwtRegisteredClaimNames.Sub] = userId.Value.ToString();
        }

        return WriteToken(claims).Token;
    }

    private IssuedToken WriteToken(IDictionary<string, object> claims)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }

        if (string.IsNullOrWhiteSpace(_options.EncryptionKey) || _options.EncryptionKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:EncryptionKey must be configured with at least 32 characters.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var encryptionKey = new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(_options.EncryptionKey)));
        var expiresAt = DateTimeOffset.UtcNow.AddHours(_options.ExpiryHours);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = claims,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
            EncryptingCredentials = new EncryptingCredentials(
                encryptionKey,
                SecurityAlgorithms.Aes256KeyWrap,
                SecurityAlgorithms.Aes256CbcHmacSha512)
        };

        return new IssuedToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
