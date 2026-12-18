namespace Retro.Application.Feedback.Dtos;

public sealed class CreateFeedbackGroupRequest
{
    public Guid ColumnId { get; init; }

    public required string Title { get; init; }
}
