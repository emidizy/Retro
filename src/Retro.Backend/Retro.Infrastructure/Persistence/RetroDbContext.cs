using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Outbox.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Summaries.Entities;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;

namespace Retro.Infrastructure.Persistence;

public sealed class RetroDbContext(DbContextOptions<RetroDbContext> options) : DbContext(options), IRetroDbContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();

    public DbSet<WorkspaceInvitation> WorkspaceInvitations => Set<WorkspaceInvitation>();

    public DbSet<PlanLimit> PlanLimits => Set<PlanLimit>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public DbSet<Retrospective> Retrospectives => Set<Retrospective>();

    public DbSet<RetrospectiveParticipant> Participants => Set<RetrospectiveParticipant>();

    public DbSet<RetrospectiveColumn> RetrospectiveColumns => Set<RetrospectiveColumn>();

    public DbSet<FeedbackItem> FeedbackItems => Set<FeedbackItem>();

    public DbSet<FeedbackDraft> FeedbackDrafts => Set<FeedbackDraft>();

    public DbSet<FeedbackGroup> FeedbackGroups => Set<FeedbackGroup>();

    public DbSet<Reaction> Reactions => Set<Reaction>();

    public DbSet<Vote> Votes => Set<Vote>();

    public DbSet<ActionItem> ActionItems => Set<ActionItem>();

    public DbSet<SummaryShare> SummaryShares => Set<SummaryShare>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RetroDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
