namespace Retro.Application.Dtos.Feedback;

public sealed class UpdateFeedbackRequest
{
    public required string Content { get; init; }

    public bool IsAnonymous { get; init; }
}
