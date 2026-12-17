using Retro.Domain.Feedback.Enums;

namespace Retro.Application.Summaries.Dtos;

public sealed class FeedbackSummaryDto
{
    public Guid Id { get; init; }

    public required string Content { get; init; }

    public FeedbackCategory Category { get; init; }

    public string? GroupTitle { get; init; }

    public int VoteCount { get; init; }

    public int ReactionCount { get; init; }

    public required string AuthorDisplayName { get; init; }

    public bool IsAnonymous { get; init; }

    public DateTime CreatedAt { get; init; }
}
