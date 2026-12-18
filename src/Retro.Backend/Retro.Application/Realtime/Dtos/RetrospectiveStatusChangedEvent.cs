using Retro.Application.Retrospectives.Dtos;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Realtime.Dtos;

public sealed class RetrospectiveStatusChangedEvent
{
    public Guid RetrospectiveId { get; init; }

    public RetrospectiveStatus Status { get; init; }

    public bool IsFeedbackLocked { get; init; }

    public DateTime? StartsAt { get; init; }

    public DateTime? CompletedAt { get; init; }

    public RetrospectiveIceBreakerStateDto IceBreaker { get; init; } = new();
}
