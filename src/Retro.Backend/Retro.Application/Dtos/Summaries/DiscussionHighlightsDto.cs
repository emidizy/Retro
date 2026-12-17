namespace Retro.Application.Dtos.Summaries;

public sealed class DiscussionHighlightsDto
{
    public IReadOnlyList<FeedbackSummaryDto> MostVoted { get; init; } = [];

    public IReadOnlyList<FeedbackSummaryDto> MostReacted { get; init; } = [];

    public IReadOnlyList<FeedbackGroupSummaryDto> Groups { get; init; } = [];
}
