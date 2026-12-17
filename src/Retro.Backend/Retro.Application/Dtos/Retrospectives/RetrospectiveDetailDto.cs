using Retro.Application.Dtos.ActionItems;
using Retro.Application.Dtos.Feedback;
using Retro.Application.Dtos.Groups;

namespace Retro.Application.Dtos.Retrospectives;

public sealed class RetrospectiveDetailDto : RetrospectiveDto
{
    public IReadOnlyList<ParticipantDto> Participants { get; init; } = [];

    public IReadOnlyList<FeedbackDto> Feedback { get; init; } = [];

    public IReadOnlyList<FeedbackGroupDto> Groups { get; init; } = [];

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    public bool IsFacilitator { get; init; }

    public Guid? CurrentParticipantId { get; init; }

    public int VotesUsed { get; init; }

    public int VotesRemaining { get; init; }
}
