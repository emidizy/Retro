namespace Retro.Application.Dtos.Retrospectives;

public sealed class ParticipantDto
{
    public Guid Id { get; init; }

    public required string DisplayName { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsFacilitator { get; init; }

    public bool IsCurrentParticipant { get; init; }

    public DateTime JoinedAt { get; init; }

    public DateTime LastSeenAt { get; init; }
}
