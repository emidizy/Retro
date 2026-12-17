namespace Retro.Application.Feedback.Dtos;

public sealed class MoveFeedbackRequest
{
    public Guid? ColumnId { get; init; }

    public Guid? GroupId { get; init; }

    public bool RemoveFromGroup { get; init; }
}
