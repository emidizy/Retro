namespace Retro.Application.Workspaces.Dtos;

public sealed class WorkspaceMemberPageDto
{
    public IReadOnlyList<WorkspaceMemberDto> Items { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
