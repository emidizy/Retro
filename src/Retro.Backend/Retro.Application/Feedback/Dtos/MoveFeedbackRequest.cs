using Retro.Domain.Feedback.Enums;

namespace Retro.Application.Feedback.Dtos;

public sealed class MoveFeedbackRequest
{
    public FeedbackCategory? Category { get; init; }

    public Guid? GroupId { get; init; }

    public bool RemoveFromGroup { get; init; }
}
