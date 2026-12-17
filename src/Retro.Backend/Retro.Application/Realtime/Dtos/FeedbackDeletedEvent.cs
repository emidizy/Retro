namespace Retro.Application.Realtime.Dtos;

public sealed class FeedbackDeletedEvent
{
    public Guid FeedbackItemId { get; init; }

    public Guid RetrospectiveId { get; init; }
}
