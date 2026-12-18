using Microsoft.EntityFrameworkCore;
using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Outbox.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Summaries.Entities;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;

namespace Retro.Application.Common;

public interface IRetroDbContext
{
    DbSet<User> Users { get; }

    DbSet<Workspace> Workspaces { get; }

    DbSet<WorkspaceMember> WorkspaceMembers { get; }

    DbSet<WorkspaceInvitation> WorkspaceInvitations { get; }

    DbSet<PlanLimit> PlanLimits { get; }

    DbSet<Team> Teams { get; }

    DbSet<TeamMember> TeamMembers { get; }

    DbSet<Retrospective> Retrospectives { get; }

    DbSet<RetrospectiveParticipant> Participants { get; }

    DbSet<RetrospectiveColumn> RetrospectiveColumns { get; }

    DbSet<FeedbackItem> FeedbackItems { get; }

    DbSet<FeedbackDraft> FeedbackDrafts { get; }

    DbSet<FeedbackGroup> FeedbackGroups { get; }

    DbSet<Reaction> Reactions { get; }

    DbSet<Vote> Votes { get; }

    DbSet<ActionItem> ActionItems { get; }

    DbSet<SummaryShare> SummaryShares { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
