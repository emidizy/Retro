namespace Retro.Application.Realtime.Dtos;

public sealed class ActionItemDeletedEvent
{
    public Guid ActionItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
