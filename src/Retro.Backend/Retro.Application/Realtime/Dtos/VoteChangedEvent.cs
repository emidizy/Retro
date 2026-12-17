namespace Retro.Application.Realtime.Dtos;

public sealed class VoteChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public int VoteCount { get; init; }
}
