using Retro.Domain.Engagement.Enums;

namespace Retro.Application.Realtime.Dtos;

public sealed class ReactionChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }
}
