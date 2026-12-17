using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Realtime;

public sealed class RetrospectiveStatusChangedEvent
{
    public Guid RetrospectiveId { get; init; }

    public RetrospectiveStatus Status { get; init; }

    public bool IsFeedbackLocked { get; init; }

    public DateTime? StartsAt { get; init; }

    public DateTime? CompletedAt { get; init; }
}
