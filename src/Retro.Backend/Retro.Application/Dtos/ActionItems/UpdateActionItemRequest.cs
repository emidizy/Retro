using Retro.Domain.Enums;

namespace Retro.Application.Dtos.ActionItems;

public sealed class UpdateActionItemRequest
{
    public required string Description { get; init; }

    public Guid? AssignedToParticipantId { get; init; }

    public DateOnly? DueDate { get; init; }

    public ActionItemStatus Status { get; init; }
}
