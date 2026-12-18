namespace Retro.Application.Feedback.Dtos;

public sealed class FeedbackDraftDto
{
    public Guid Id { get; init; }

    public Guid ColumnId { get; init; }

    public required string Content { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsPrivate { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }
}
