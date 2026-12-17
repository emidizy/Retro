using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Models;
using Retro.Application.Identity.Options;

namespace Retro.Infrastructure.Authentication;

public sealed class GoogleTokenValidator(
    IOptions<GoogleAuthOptions> options,
    ILogger<GoogleTokenValidator> logger) : IGoogleTokenValidator
{
    public async Task<Result<GoogleUserInfo>> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        var clientId = options.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            logger.LogError("Google sign-in is not configured: {Section}:ClientId is empty.", GoogleAuthOptions.SectionName);
            return Result<GoogleUserInfo>.Failure("Google sign-in is not configured.");
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = [clientId]
                });

            if (!payload.EmailVerified)
            {
                logger.LogWarning("Google account with an unverified email was rejected.");
                return Result<GoogleUserInfo>.Failure("The Google account email is not verified.");
            }

            var name = payload.Name;
            if (string.IsNullOrWhiteSpace(name))
            {
                name = $"{payload.GivenName} {payload.FamilyName}".Trim();
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                name = payload.Email;
            }

            return Result<GoogleUserInfo>.Success(new GoogleUserInfo(
                payload.Subject,
                payload.Email,
                name,
                payload.Picture));
        }
        catch (InvalidJwtException exception)
        {
            logger.LogWarning(exception, "Google ID token validation failed.");
            return Result<GoogleUserInfo>.Failure("The Google token is not valid.", ResultError.Unauthorized);
        }
    }
}
