using Retro.Domain.Feedback.Enums;

namespace Retro.Application.Summaries.Dtos;

public sealed class SummaryCategoryDto
{
    public FeedbackCategory Category { get; init; }

    public IReadOnlyList<FeedbackSummaryDto> Items { get; init; } = [];
}
