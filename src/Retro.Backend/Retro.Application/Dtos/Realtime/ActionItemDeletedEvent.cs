namespace Retro.Application.Dtos.Realtime;

public sealed class ActionItemDeletedEvent
{
    public Guid ActionItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
