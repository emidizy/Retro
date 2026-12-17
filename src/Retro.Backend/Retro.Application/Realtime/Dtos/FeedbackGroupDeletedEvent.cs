namespace Retro.Application.Realtime.Dtos;

public sealed class FeedbackGroupDeletedEvent
{
    public Guid FeedbackGroupId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
