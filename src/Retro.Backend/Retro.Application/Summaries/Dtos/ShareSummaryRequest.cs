namespace Retro.Application.Summaries.Dtos;

public sealed class ShareSummaryRequest
{
    public bool AllTeams { get; init; }

    public List<Guid> TeamIds { get; init; } = [];
}
