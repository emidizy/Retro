using Retro.Application.ActionItems.Dtos;
using Retro.Application.Feedback.Dtos;

namespace Retro.Application.Retrospectives.Dtos;

public sealed class RetrospectiveDetailDto : RetrospectiveDto
{
    public IReadOnlyList<RetrospectiveColumnDto> Columns { get; init; } = [];

    public IReadOnlyList<ParticipantDto> Participants { get; init; } = [];

    public IReadOnlyList<FeedbackDto> Feedback { get; init; } = [];

    public IReadOnlyList<FeedbackGroupDto> Groups { get; init; } = [];

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    public bool IsFacilitator { get; init; }

    public Guid? CurrentParticipantId { get; init; }

    public RetrospectiveReviewStateDto ReviewState { get; init; } = new();

    public RetrospectiveIceBreakerStateDto IceBreaker { get; init; } = new();

    public int VotesUsed { get; init; }

    public int VotesRemaining { get; init; }
}
