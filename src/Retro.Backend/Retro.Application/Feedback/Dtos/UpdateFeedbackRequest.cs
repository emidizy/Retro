namespace Retro.Application.Feedback.Dtos;

public sealed class UpdateFeedbackRequest
{
    public required string Content { get; init; }

    public bool IsAnonymous { get; init; }
}
