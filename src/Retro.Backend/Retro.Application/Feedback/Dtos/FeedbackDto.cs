using Retro.Application.Engagement.Dtos;

namespace Retro.Application.Feedback.Dtos;

public sealed class FeedbackDto
{
    public Guid Id { get; init; }

    public Guid RetrospectiveId { get; init; }

    public required string Content { get; init; }

    public Guid ColumnId { get; init; }

    public Guid? GroupId { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsPrivate { get; init; }

    public Guid? AuthorParticipantId { get; init; }

    public required string AuthorDisplayName { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public int VoteCount { get; init; }

    public IReadOnlyList<ReactionSummaryDto> ReactionCounts { get; init; } = [];

    public bool HasVoted { get; init; }

    public bool IsOwn { get; init; }
}
