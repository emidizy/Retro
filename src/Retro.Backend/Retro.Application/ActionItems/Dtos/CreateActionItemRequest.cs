namespace Retro.Application.ActionItems.Dtos;

public sealed class CreateActionItemRequest
{
    public required string Description { get; init; }

    public Guid? FeedbackItemId { get; init; }

    public Guid? AssignedToParticipantId { get; init; }

    public DateOnly? DueDate { get; init; }
}
