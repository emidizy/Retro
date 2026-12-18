namespace Retro.Application.Summaries.Dtos;

public sealed class SummaryCategoryDto
{
    public Guid ColumnId { get; init; }

    public required string Title { get; init; }

    public int Position { get; init; }

    public IReadOnlyList<FeedbackSummaryDto> Items { get; init; } = [];
}
