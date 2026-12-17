using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Feedback;

public sealed class MoveFeedbackRequest
{
    public FeedbackCategory? Category { get; init; }

    public Guid? GroupId { get; init; }

    public bool RemoveFromGroup { get; init; }
}
