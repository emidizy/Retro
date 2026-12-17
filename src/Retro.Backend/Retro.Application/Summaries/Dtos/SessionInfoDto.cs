namespace Retro.Application.Summaries.Dtos;

public sealed class SessionInfoDto
{
    public required string TeamName { get; init; }

    public required string Title { get; init; }

    public DateTime Date { get; init; }

    public int ParticipantCount { get; init; }
}
