using Retro.Application.Engagement.Dtos;
using Retro.Application.Feedback.Dtos;
using Retro.Domain.Feedback.Entities;

namespace Retro.Application.Feedback.Mappings;

public static class FeedbackMappings
{
    public static FeedbackDto ToDto(this FeedbackItem item, Guid? callerParticipantId)
    {
        var anonymous = item.IsAnonymous || item.Participant?.IsAnonymous == true;
        var reactions = item.Reactions
            .GroupBy(r => r.ReactionType)
            .OrderBy(g => g.Key)
            .Select(group => new ReactionSummaryDto
            {
                ReactionType = group.Key,
                Count = group.Count(),
                ReactedByMe = callerParticipantId.HasValue && group.Any(r => r.ParticipantId == callerParticipantId.Value)
            })
            .ToList();

        return new FeedbackDto
        {
            Id = item.Id,
            RetrospectiveId = item.RetrospectiveId,
            Content = item.Content,
            ColumnId = item.ColumnId,
            GroupId = item.GroupId,
            IsAnonymous = anonymous,
            IsPrivate = item.IsPrivate,
            AuthorParticipantId = anonymous ? null : item.ParticipantId,
            AuthorDisplayName = anonymous ? "Anonymous" : item.Participant?.DisplayName ?? "Unknown",
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
            VoteCount = item.Votes.Count,
            ReactionCounts = reactions,
            HasVoted = callerParticipantId.HasValue && item.Votes.Any(v => v.ParticipantId == callerParticipantId.Value),
            IsOwn = callerParticipantId.HasValue && item.ParticipantId == callerParticipantId.Value
        };
    }

    public static FeedbackGroupDto ToDto(this FeedbackGroup group, int feedbackCount) => new()
    {
        Id = group.Id,
        RetrospectiveId = group.RetrospectiveId,
        ColumnId = group.ColumnId,
        Title = group.Title,
        CreatedAt = group.CreatedAt,
        UpdatedAt = group.UpdatedAt,
        FeedbackCount = feedbackCount
    };
}
