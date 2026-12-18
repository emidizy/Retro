using Retro.Application.ActionItems.Dtos;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Summaries.Dtos;

public sealed class RetrospectiveSummaryDto
{
    public required SessionInfoDto Session { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; }

    public bool CanViewBoard { get; init; }

    public IReadOnlyList<SummaryCategoryDto> Categories { get; init; } = [];

    public required DiscussionHighlightsDto DiscussionHighlights { get; init; }

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    public required SummaryStatisticsDto Statistics { get; init; }
}
