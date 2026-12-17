namespace Retro.Application.Dtos.Realtime;

public sealed class FeedbackDeletedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
