using Retro.Application.Dtos.ActionItems;

namespace Retro.Application.Dtos.Summaries;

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
