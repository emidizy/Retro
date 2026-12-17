namespace Retro.Application.Common;

public sealed record GoogleUserInfo(string Subject, string Email, string Name, string? PictureUrl);

public interface IGoogleTokenValidator
{
    Task<Result<GoogleUserInfo>> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

public interface IJwtTokenService
{
    string CreateUserToken(Guid userId, string email, string displayName);

    string CreateParticipantToken(Guid participantId, Guid retrospectiveId, Guid? userId);
}

public enum RetrospectiveEventType
{
    ParticipantJoined,
    ParticipantLeft,
    FeedbackCreated,
    FeedbackUpdated,
    FeedbackDeleted,
    FeedbackGroupCreated,
    FeedbackGroupUpdated,
    FeedbackGroupDeleted,
    FeedbackMoved,
    ReactionAdded,
    ReactionRemoved,
    VoteAdded,
    VoteRemoved,
    ActionItemCreated,
    ActionItemUpdated,
    ActionItemDeleted,
    RetrospectiveStatusChanged
}

public interface IRetrospectiveNotifier
{
    Task NotifyAsync(
        Guid retrospectiveId,
        RetrospectiveEventType eventType,
        object payload,
        CancellationToken cancellationToken = default);
}
