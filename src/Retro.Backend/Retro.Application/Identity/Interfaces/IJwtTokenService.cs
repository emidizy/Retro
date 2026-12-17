namespace Retro.Application.Identity.Interfaces;

public interface IJwtTokenService
{
    string CreateUserToken(Guid userId);

    string CreateParticipantToken(Guid participantId, Guid retrospectiveId, Guid? userId);
}
