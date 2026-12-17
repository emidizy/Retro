using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Realtime;

public sealed class ReactionChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }
}
