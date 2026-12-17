using Retro.Domain.ActionItems.Enums;

namespace Retro.Application.ActionItems.Dtos;

public sealed class ActionItemDto
{
    public Guid Id { get; init; }

    public Guid RetrospectiveId { get; init; }

    public Guid? FeedbackItemId { get; init; }

    public required string Description { get; init; }

    public Guid? AssignedToParticipantId { get; init; }

    public string? AssignedToDisplayName { get; init; }

    public DateOnly? DueDate { get; init; }

    public ActionItemStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }
}
