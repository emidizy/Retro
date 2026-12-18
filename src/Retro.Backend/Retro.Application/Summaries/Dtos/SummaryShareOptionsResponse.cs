namespace Retro.Application.Summaries.Dtos;

public sealed class SummaryShareOptionsResponse
{
    public Guid WorkspaceId { get; init; }

    public bool AllowsSummarySharing { get; init; }

    public bool CanManageShares { get; init; }

    public IReadOnlyList<SummaryShareTeamDto> Teams { get; init; } = [];
}
