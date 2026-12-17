using Retro.Application.Retrospectives.Dtos;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Application.Retrospectives.Mappings;

public static class ParticipantMappings
{
    public static string PublicDisplayName(this RetrospectiveParticipant participant)
        => participant.IsAnonymous ? "Anonymous" : participant.DisplayName;

    public static ParticipantDto ToDto(
        this RetrospectiveParticipant participant,
        Guid facilitatorUserId,
        Guid? currentParticipantId) => new()
        {
            Id = participant.Id,
            DisplayName = participant.PublicDisplayName(),
            IsAnonymous = participant.IsAnonymous,
            IsFacilitator = participant.UserId.HasValue && participant.UserId.Value == facilitatorUserId,
            IsCurrentParticipant = currentParticipantId.HasValue && participant.Id == currentParticipantId.Value,
            JoinedAt = participant.JoinedAt,
            LastSeenAt = participant.LastSeenAt
        };
}
