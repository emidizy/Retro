namespace Retro.Application.Summaries.Dtos;

public sealed class SummaryShareTeamDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsShared { get; init; }
}
