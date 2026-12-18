using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Dtos;

public sealed class UpdateReviewStateRequest
{
    public bool Active { get; init; }

    public ReviewFilterType Filter { get; init; } = ReviewFilterType.All;

    public Guid? FilterParticipantId { get; init; }

    public Guid? SpeakerParticipantId { get; init; }

    public bool FocusActive { get; init; }

    public string? FocusEntryKey { get; init; }
}
