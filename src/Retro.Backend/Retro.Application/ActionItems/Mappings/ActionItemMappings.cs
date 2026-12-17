using Retro.Application.ActionItems.Dtos;
using Retro.Application.Retrospectives.Mappings;
using Retro.Domain.ActionItems.Entities;

namespace Retro.Application.ActionItems.Mappings;

public static class ActionItemMappings
{
    public static ActionItemDto ToDto(this ActionItem item) => new()
    {
        Id = item.Id,
        RetrospectiveId = item.RetrospectiveId,
        FeedbackItemId = item.FeedbackItemId,
        Description = item.Description,
        AssignedToParticipantId = item.AssignedToParticipantId,
        AssignedToDisplayName = item.AssignedToParticipant is null
            ? null
            : item.AssignedToParticipant.PublicDisplayName(),
        DueDate = item.DueDate,
        Status = item.Status,
        CreatedAt = item.CreatedAt,
        UpdatedAt = item.UpdatedAt
    };
}
