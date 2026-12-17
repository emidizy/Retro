namespace Retro.Application.Common;

public sealed record CallerContext(Guid? UserId, Guid? ParticipantId, Guid? RetrospectiveId)
{
    public static readonly CallerContext Anonymous = new(null, null, null);

    public bool IsAuthenticatedUser => UserId.HasValue;

    public bool HasParticipantToken => ParticipantId.HasValue && RetrospectiveId.HasValue;

    public bool IsParticipantOf(Guid retrospectiveId)
        => ParticipantId.HasValue && RetrospectiveId == retrospectiveId;
}
