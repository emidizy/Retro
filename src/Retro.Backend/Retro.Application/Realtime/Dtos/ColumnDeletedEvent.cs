namespace Retro.Application.Realtime.Dtos;

public sealed class ColumnDeletedEvent
{
    public Guid ColumnId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
