namespace Retro.Application.Identity.Interfaces;

public sealed record IssuedToken(string Token, DateTimeOffset ExpiresAt);

public interface IJwtTokenService
{
    IssuedToken CreateUserToken(Guid userId);

    string CreateParticipantToken(Guid participantId, Guid retrospectiveId, Guid? userId);
}
