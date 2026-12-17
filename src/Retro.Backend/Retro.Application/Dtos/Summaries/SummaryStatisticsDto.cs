namespace Retro.Application.Dtos.Summaries;

public sealed class SummaryStatisticsDto
{
    public int TotalFeedbackItems { get; init; }

    public int TotalVotes { get; init; }

    public int TotalReactions { get; init; }

    public int GroupCount { get; init; }

    public int ActionItemCount { get; init; }

    public int ParticipantCount { get; init; }
}
