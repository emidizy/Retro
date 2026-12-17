using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

public sealed class SessionInfoDto
{
    public required string TeamName { get; init; }

    public required string Title { get; init; }

    public DateTime Date { get; init; }

    public int ParticipantCount { get; init; }
}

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

public sealed class FeedbackGroupSummaryDto
{
    public Guid Id { get; init; }

    public required string Title { get; init; }

    public IReadOnlyList<FeedbackSummaryDto> Items { get; init; } = [];
}

public sealed class DiscussionHighlightsDto
{
    public IReadOnlyList<FeedbackSummaryDto> MostVoted { get; init; } = [];

    public IReadOnlyList<FeedbackSummaryDto> MostReacted { get; init; } = [];

    public IReadOnlyList<FeedbackGroupSummaryDto> Groups { get; init; } = [];
}

public sealed class SummaryStatisticsDto
{
    public int TotalFeedbackItems { get; init; }

    public int TotalVotes { get; init; }

    public int TotalReactions { get; init; }

    public int GroupCount { get; init; }

    public int ActionItemCount { get; init; }

    public int ParticipantCount { get; init; }
}

public sealed class RetrospectiveSummaryDto
{
    public required SessionInfoDto Session { get; init; }

    public IReadOnlyList<FeedbackSummaryDto> WhatWentWell { get; init; } = [];

    public IReadOnlyList<FeedbackSummaryDto> Challenges { get; init; } = [];

    public IReadOnlyList<FeedbackSummaryDto> ImprovementOpportunities { get; init; } = [];

    public required DiscussionHighlightsDto DiscussionHighlights { get; init; }

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    public required SummaryStatisticsDto Statistics { get; init; }
}

public enum ExportFormat
{
    Markdown,
    Csv
}
