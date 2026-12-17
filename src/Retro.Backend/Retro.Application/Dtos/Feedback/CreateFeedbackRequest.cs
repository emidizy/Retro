using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Feedback;

public sealed class CreateFeedbackRequest
{
    public required string Content { get; init; }

    public FeedbackCategory Category { get; init; }

    public bool IsAnonymous { get; init; }
}
