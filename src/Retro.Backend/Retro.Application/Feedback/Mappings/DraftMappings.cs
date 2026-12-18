using Retro.Application.Feedback.Dtos;
using Retro.Domain.Feedback.Entities;

namespace Retro.Application.Feedback.Mappings;

public static class DraftMappings
{
    public static FeedbackDraftDto ToDto(this FeedbackDraft draft) => new()
    {
        Id = draft.Id,
        ColumnId = draft.ColumnId,
        Content = draft.Content,
        IsAnonymous = draft.IsAnonymous,
        IsPrivate = draft.IsPrivate,
        CreatedAt = draft.CreatedAt,
        UpdatedAt = draft.UpdatedAt
    };
}
