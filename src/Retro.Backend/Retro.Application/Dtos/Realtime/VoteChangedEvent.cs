namespace Retro.Application.Dtos.Realtime;

public sealed class VoteChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public int VoteCount { get; init; }
}
