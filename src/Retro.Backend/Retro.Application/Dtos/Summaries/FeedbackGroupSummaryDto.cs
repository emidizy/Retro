namespace Retro.Application.Dtos.Summaries;

public sealed class FeedbackGroupSummaryDto
{
    public Guid Id { get; init; }

    public required string Title { get; init; }

    public IReadOnlyList<FeedbackSummaryDto> Items { get; init; } = [];
}
