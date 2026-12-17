using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

public sealed class FeedbackDto
{
    public Guid Id { get; init; }

    public Guid RetrospectiveId { get; init; }

    public required string Content { get; init; }

    public FeedbackCategory Category { get; init; }

    public Guid? GroupId { get; init; }

    public bool IsAnonymous { get; init; }

    public required string AuthorDisplayName { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public int VoteCount { get; init; }

    public IReadOnlyList<ReactionSummaryDto> ReactionCounts { get; init; } = [];

    public bool HasVoted { get; init; }

    public bool IsOwn { get; init; }
}

public sealed class ReactionSummaryDto
{
    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }

    public bool ReactedByMe { get; init; }
}

public sealed class CreateFeedbackRequest
{
    public required string Content { get; init; }

    public FeedbackCategory Category { get; init; }

    public bool IsAnonymous { get; init; }
}

public sealed class UpdateFeedbackRequest
{
    public required string Content { get; init; }

    public bool IsAnonymous { get; init; }
}

public sealed class MoveFeedbackRequest
{
    public FeedbackCategory? Category { get; init; }

    public Guid? GroupId { get; init; }

    public bool RemoveFromGroup { get; init; }
}

public sealed class FeedbackGroupDto
{
    public Guid Id { get; init; }

    public Guid RetrospectiveId { get; init; }

    public required string Title { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public int FeedbackCount { get; init; }
}

public sealed class CreateFeedbackGroupRequest
{
    public required string Title { get; init; }
}

public sealed class UpdateFeedbackGroupRequest
{
    public required string Title { get; init; }
}

public sealed class AddFeedbackToGroupRequest
{
    public Guid FeedbackItemId { get; init; }
}

public sealed class AddReactionRequest
{
    public ReactionType ReactionType { get; init; }
}
