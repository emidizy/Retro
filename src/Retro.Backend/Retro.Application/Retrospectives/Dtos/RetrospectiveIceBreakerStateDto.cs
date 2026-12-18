namespace Retro.Application.Retrospectives.Dtos;

public sealed class RetrospectiveIceBreakerStateDto
{
    public int TopicIndex { get; init; }

    public string? Topic { get; init; }

    public IReadOnlyList<Guid> TurnOrder { get; init; } = [];

    public Guid? CurrentSpeakerParticipantId { get; init; }
}
