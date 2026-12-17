using Microsoft.EntityFrameworkCore;
using Retro.Domain.Entities;

namespace Retro.Application.Common;

public interface IRetroDbContext
{
    DbSet<User> Users { get; }

    DbSet<Workspace> Workspaces { get; }

    DbSet<WorkspaceMember> WorkspaceMembers { get; }

    DbSet<Team> Teams { get; }

    DbSet<Retrospective> Retrospectives { get; }

    DbSet<RetrospectiveParticipant> Participants { get; }

    DbSet<FeedbackItem> FeedbackItems { get; }

    DbSet<FeedbackGroup> FeedbackGroups { get; }

    DbSet<Reaction> Reactions { get; }

    DbSet<Vote> Votes { get; }

    DbSet<ActionItem> ActionItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
