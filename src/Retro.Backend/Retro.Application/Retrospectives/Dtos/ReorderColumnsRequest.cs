namespace Retro.Application.Retrospectives.Dtos;

public sealed class ReorderColumnsRequest
{
    public required IReadOnlyList<Guid> ColumnIds { get; init; }
}
