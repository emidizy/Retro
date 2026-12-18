namespace Retro.Application.Feedback.Dtos;

public sealed class GroupWithFeedbackResponse
{
    public required FeedbackGroupDto Group { get; init; }

    public IReadOnlyList<Guid> MovedFeedbackIds { get; init; } = [];
}
