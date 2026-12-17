namespace Retro.Application.Dtos.Retrospectives;

public sealed class JoinRetrospectiveResponse
{
    public required string Token { get; init; }

    public Guid ParticipantId { get; init; }

    public Guid RetrospectiveId { get; init; }

    public required string DisplayName { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsFacilitator { get; init; }
}
