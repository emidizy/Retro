using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Dtos;

public sealed class RetrospectiveReviewStateDto
{
    public bool Active { get; init; }

    public ReviewFilterType Filter { get; init; }

    public Guid? FilterParticipantId { get; init; }

    public Guid? SpeakerParticipantId { get; init; }

    public bool FocusActive { get; init; }

    public string? FocusEntryKey { get; init; }
}
