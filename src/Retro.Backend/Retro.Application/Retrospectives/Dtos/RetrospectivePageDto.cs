namespace Retro.Application.Retrospectives.Dtos;

public sealed class RetrospectivePageDto
{
    public required IReadOnlyList<RetrospectiveDto> Items { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
