namespace Retro.Application.Retrospectives.Dtos;

public sealed class RetrospectiveColumnDto
{
    public Guid Id { get; init; }

    public required string Title { get; init; }

    public int Position { get; init; }
}
