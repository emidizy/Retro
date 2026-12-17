namespace Retro.Application.Feedback.Dtos;

public sealed class CreateFeedbackRequest
{
    public required string Content { get; init; }

    public Guid ColumnId { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsPrivate { get; init; }
}
