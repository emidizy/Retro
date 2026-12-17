using Microsoft.EntityFrameworkCore;
using Retro.Application.ActionItems.Mappings;
using Retro.Application.Common;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Interfaces;
using Retro.Application.Summaries.Mappings;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Summaries.Services;

public sealed class SummaryService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetroMetrics metrics) : ISummaryService
{
    public async Task<Result<RetrospectiveSummaryDto>> GenerateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<RetrospectiveSummaryDto>.Failure(accessible.Message, accessible.Error);
        }

        if (accessible.Data!.Status != RetrospectiveStatus.Completed)
        {
            return Result<RetrospectiveSummaryDto>.Failure(
                "Complete the retrospective before generating a summary.",
                ResultError.Conflict);
        }

        var session = await db.Retrospectives
            .AsNoTracking()
            .Where(r => r.Id == retrospectiveId)
            .Select(r => new
            {
                r.Title,
                TeamName = r.Team.Name,
                r.CompletedAt,
                r.CreatedAt
            })
            .SingleAsync(cancellationToken);

        var participants = await db.Participants
            .AsNoTracking()
            .Where(p => p.RetrospectiveId == retrospectiveId)
            .ToListAsync(cancellationToken);
        var feedback = await db.FeedbackItems
            .AsNoTracking()
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .Where(f => f.RetrospectiveId == retrospectiveId)
            .ToListAsync(cancellationToken);
        var groups = await db.FeedbackGroups
            .AsNoTracking()
            .Where(g => g.RetrospectiveId == retrospectiveId)
            .OrderBy(g => g.CreatedAt)
            .ToListAsync(cancellationToken);
        var actions = await db.ActionItems
            .AsNoTracking()
            .Include(a => a.AssignedToParticipant)
            .Where(a => a.RetrospectiveId == retrospectiveId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var groupTitles = groups.ToDictionary(g => g.Id, g => g.Title);
        var summaries = feedback.ToDictionary(
            f => f.Id,
            f => f.ToSummaryDto(f.GroupId.HasValue ? groupTitles.GetValueOrDefault(f.GroupId.Value) : null));

        var byCategory = feedback
            .Where(f => f.Category == FeedbackCategory.WentWell)
            .OrderByDescending(f => f.Votes.Count)
            .ThenBy(f => f.CreatedAt)
            .Select(f => summaries[f.Id])
            .ToList();
        var challenges = feedback
            .Where(f => f.Category == FeedbackCategory.DidNotGoWell)
            .OrderByDescending(f => f.Votes.Count)
            .ThenBy(f => f.CreatedAt)
            .Select(f => summaries[f.Id])
            .ToList();
        var improvements = feedback
            .Where(f => f.Category == FeedbackCategory.Improvement)
            .OrderByDescending(f => f.Votes.Count)
            .ThenBy(f => f.CreatedAt)
            .Select(f => summaries[f.Id])
            .ToList();

        var mostVoted = summaries.Values
            .Where(s => s.VoteCount > 0)
            .OrderByDescending(s => s.VoteCount)
            .ThenBy(s => s.CreatedAt)
            .Take(5)
            .ToList();
        var mostReacted = summaries.Values
            .Where(s => s.ReactionCount > 0)
            .OrderByDescending(s => s.ReactionCount)
            .ThenBy(s => s.CreatedAt)
            .Take(5)
            .ToList();
        var groupedTopics = groups
            .Select(g => new FeedbackGroupSummaryDto
            {
                Id = g.Id,
                Title = g.Title,
                Items = feedback
                    .Where(f => f.GroupId == g.Id)
                    .OrderByDescending(f => f.Votes.Count)
                    .ThenBy(f => f.CreatedAt)
                    .Select(f => summaries[f.Id])
                    .ToList()
            })
            .ToList();

        var summary = new RetrospectiveSummaryDto
        {
            Session = new SessionInfoDto
            {
                TeamName = session.TeamName,
                Title = session.Title,
                Date = session.CompletedAt ?? session.CreatedAt,
                ParticipantCount = participants.Count
            },
            WhatWentWell = byCategory,
            Challenges = challenges,
            ImprovementOpportunities = improvements,
            DiscussionHighlights = new DiscussionHighlightsDto
            {
                MostVoted = mostVoted,
                MostReacted = mostReacted,
                Groups = groupedTopics
            },
            ActionItems = actions.Select(a => a.ToDto()).ToList(),
            Statistics = new SummaryStatisticsDto
            {
                TotalFeedbackItems = feedback.Count,
                TotalVotes = feedback.Sum(f => f.Votes.Count),
                TotalReactions = feedback.Sum(f => f.Reactions.Count),
                GroupCount = groups.Count,
                ActionItemCount = actions.Count,
                ParticipantCount = participants.Count
            }
        };

        metrics.SummaryGenerated();
        return Result<RetrospectiveSummaryDto>.Success(summary);
    }
}
