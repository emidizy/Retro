using Retro.Domain.Feedback.Enums;

namespace Retro.Application.Feedback.Dtos;

public sealed class CreateFeedbackRequest
{
    public required string Content { get; init; }

    public FeedbackCategory Category { get; init; }

    public bool IsAnonymous { get; init; }
}
