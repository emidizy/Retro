using Retro.Domain.ActionItems.Enums;

namespace Retro.Application.ActionItems.Dtos;

public sealed class UpdateActionItemRequest
{
    public required string Description { get; init; }

    public Guid? AssignedToParticipantId { get; init; }

    public DateOnly? DueDate { get; init; }

    public ActionItemStatus Status { get; init; }
}
