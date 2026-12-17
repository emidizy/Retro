using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

public sealed class FeedbackDeletedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}

public sealed class FeedbackGroupDeletedEvent
{
    public Guid FeedbackGroupId { get; init; }

    public Guid RetrospectiveId { get; init; }
}

public sealed class ReactionChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }
}

public sealed class VoteChangedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid ParticipantId { get; init; }

    public int VoteCount { get; init; }
}

public sealed class ActionItemDeletedEvent
{
    public Guid ActionItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}

public sealed class RetrospectiveStatusChangedEvent
{
    public Guid RetrospectiveId { get; init; }

    public RetrospectiveStatus Status { get; init; }

    public bool IsFeedbackLocked { get; init; }

    public DateTime? StartsAt { get; init; }

    public DateTime? CompletedAt { get; init; }
}
