namespace Retro.Application.Feedback.Dtos;

public sealed class FeedbackGroupDto
{
    public Guid Id { get; init; }

    public Guid RetrospectiveId { get; init; }

    public Guid ColumnId { get; init; }

    public string? Title { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public int FeedbackCount { get; init; }
}
