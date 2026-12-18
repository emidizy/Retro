using Retro.Application.Summaries.Dtos;
using Retro.Domain.Feedback.Entities;

namespace Retro.Application.Summaries.Mappings;

public static class SummaryMappings
{
    public static FeedbackSummaryDto ToSummaryDto(this FeedbackItem item, string? groupTitle = null)
    {
        var anonymous = item.IsAnonymous || item.Participant?.IsAnonymous == true;
        return new FeedbackSummaryDto
        {
            Id = item.Id,
            Content = item.Content,
            ColumnId = item.ColumnId,
            GroupTitle = groupTitle,
            VoteCount = item.Votes.Count,
            ReactionCount = item.Reactions.Count,
            AuthorDisplayName = anonymous ? "Anonymous" : item.Participant?.DisplayName ?? "Unknown",
            IsAnonymous = item.IsAnonymous,
            CreatedAt = item.CreatedAt
        };
    }
}
