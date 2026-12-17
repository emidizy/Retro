using Retro.Application.Dtos.ActionItems;
using Retro.Application.Dtos.Auth;
using Retro.Application.Dtos.Feedback;
using Retro.Application.Dtos.Groups;
using Retro.Application.Dtos.Reactions;
using Retro.Application.Dtos.Retrospectives;
using Retro.Application.Dtos.Summaries;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Mappings;

public static class DtoMappings
{
    public static UserProfileDto ToProfileDto(this User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        ProfileImageUrl = user.ProfileImageUrl
    };

    public static string PublicDisplayName(this RetrospectiveParticipant participant)
        => participant.IsAnonymous ? "Anonymous" : participant.DisplayName;

    public static ParticipantDto ToDto(
        this RetrospectiveParticipant participant,
        Guid facilitatorUserId,
        Guid? currentParticipantId) => new()
        {
            Id = participant.Id,
            DisplayName = participant.PublicDisplayName(),
            IsAnonymous = participant.IsAnonymous,
            IsFacilitator = participant.UserId.HasValue && participant.UserId.Value == facilitatorUserId,
            IsCurrentParticipant = currentParticipantId.HasValue && participant.Id == currentParticipantId.Value,
            JoinedAt = participant.JoinedAt,
            LastSeenAt = participant.LastSeenAt
        };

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
            Category = item.Category,
            GroupId = item.GroupId,
            IsAnonymous = item.IsAnonymous,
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
        Title = group.Title,
        CreatedAt = group.CreatedAt,
        UpdatedAt = group.UpdatedAt,
        FeedbackCount = feedbackCount
    };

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

    public static FeedbackSummaryDto ToSummaryDto(this FeedbackItem item, string? groupTitle = null)
    {
        var anonymous = item.IsAnonymous || item.Participant?.IsAnonymous == true;
        return new FeedbackSummaryDto
        {
            Id = item.Id,
            Content = item.Content,
            Category = item.Category,
            GroupTitle = groupTitle,
            VoteCount = item.Votes.Count,
            ReactionCount = item.Reactions.Count,
            AuthorDisplayName = anonymous ? "Anonymous" : item.Participant?.DisplayName ?? "Unknown",
            IsAnonymous = item.IsAnonymous,
            CreatedAt = item.CreatedAt
        };
    }
}
