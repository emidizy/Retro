namespace Retro.Application.Dtos.Realtime;

public sealed class FeedbackGroupDeletedEvent
{
    public Guid FeedbackGroupId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
