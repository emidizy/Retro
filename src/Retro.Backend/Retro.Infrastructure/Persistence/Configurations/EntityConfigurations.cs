using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Outbox.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Summaries.Entities;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reference).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProfileImageUrl).HasMaxLength(1000);
        builder.Property(x => x.ExternalProvider).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ExternalProviderId).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ClosedAt);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasIndex(x => x.Reference).IsUnique();
        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => new { x.ExternalProvider, x.ExternalProviderId }).IsUnique();
    }
}

public sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("Workspaces", table =>
            table.HasCheckConstraint("CK_Workspaces_Plan", "\"Plan\" IN ('Free','Pro')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Plan).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> builder)
    {
        builder.ToTable("WorkspaceMembers", table =>
        {
            table.HasCheckConstraint("CK_WorkspaceMembers_Role", "\"Role\" IN ('Owner','Admin','Member')");
            table.HasCheckConstraint("CK_WorkspaceMembers_TeamAccessScope", "\"TeamAccessScope\" IN ('SelectedTeams','AllTeams')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.TeamAccessScope).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(TeamAccessScope.AllTeams).HasSentinel((TeamAccessScope)0);
        builder.Property(x => x.JoinedAt).IsRequired();
        builder.HasOne(x => x.Workspace).WithMany(w => w.Members).HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId }).IsUnique();
    }
}

public sealed class WorkspaceInvitationConfiguration : IEntityTypeConfiguration<WorkspaceInvitation>
{
    public void Configure(EntityTypeBuilder<WorkspaceInvitation> builder)
    {
        builder.ToTable("WorkspaceInvitations", table =>
        {
            table.HasCheckConstraint("CK_WorkspaceInvitations_Role", "\"Role\" IN ('Owner','Admin','Member')");
            table.HasCheckConstraint("CK_WorkspaceInvitations_TeamAccessScope", "\"TeamAccessScope\" IN ('SelectedTeams','AllTeams')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.TeamAccessScope).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.TeamIdsJson).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.EmailSent).IsRequired();
        builder.Property(x => x.AcceptedAt);
        builder.Property(x => x.RevokedAt);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasOne(x => x.Workspace).WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.InvitedByUser).WithMany().HasForeignKey(x => x.InvitedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.WorkspaceId, x.Email });
    }
}

public sealed class PlanLimitConfiguration : IEntityTypeConfiguration<PlanLimit>
{
    public void Configure(EntityTypeBuilder<PlanLimit> builder)
    {
        builder.ToTable("PlanLimits");
        builder.HasKey(x => x.Plan);
        builder.Property(x => x.Plan).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.MaxWorkspaces);
        builder.Property(x => x.MaxTeamsPerWorkspace);
        builder.Property(x => x.MaxMembersPerWorkspace);
        builder.Property(x => x.MaxParticipantsPerRetrospective);
        builder.Property(x => x.HistoryDays);
        builder.Property(x => x.AllowsNonClassicTemplates).IsRequired();
        builder.Property(x => x.AllowsCustomColumns).IsRequired();
        builder.Property(x => x.AllowsCsvExport).IsRequired();
        builder.Property(x => x.AllowsTeamNotifications).IsRequired();
        builder.Property(x => x.AllowsSummarySharing).IsRequired();
        builder.HasData(
            new PlanLimit(WorkspacePlan.Free, 1, 1, 8, 8, 30, false, false, false, false, false),
            new PlanLimit(WorkspacePlan.Pro, null, null, null, null, null, true, true, true, true, true));
    }
}

public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.HasOne(x => x.Workspace).WithMany(w => w.Teams).HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.JoinedAt).IsRequired();
        builder.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TeamId, x.UserId }).IsUnique();
    }
}

public sealed class SummaryShareConfiguration : IEntityTypeConfiguration<SummaryShare>
{
    public void Configure(EntityTypeBuilder<SummaryShare> builder)
    {
        builder.ToTable("SummaryShares");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SharedAt).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany().HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SharedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RetrospectiveId, x.TeamId }).IsUnique();
    }
}

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", table =>
            table.HasCheckConstraint("CK_OutboxMessages_Status", "\"Status\" IN ('Pending','Processed','Failed')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MessageType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Payload).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Attempts).IsRequired();
        builder.Property(x => x.AvailableAt).IsRequired();
        builder.Property(x => x.ProcessedAt);
        builder.Property(x => x.LastError).HasMaxLength(2000);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasIndex(x => new { x.Status, x.AvailableAt });
    }
}

public sealed class RetrospectiveConfiguration : IEntityTypeConfiguration<Retrospective>
{
    public void Configure(EntityTypeBuilder<Retrospective> builder)
    {
        builder.ToTable("Retrospectives", table =>
        {
            table.HasCheckConstraint("CK_Retrospectives_Status", "\"Status\" IN ('Draft','Collecting','IceBreaker','Discussing','Completed')");
            table.HasCheckConstraint("CK_Retrospectives_TemplateType", "\"TemplateType\" IN ('Classic','StartStopContinue','FourLs')");
            table.HasCheckConstraint("CK_Retrospectives_ReviewFilter", "\"ReviewFilter\" IN ('All','Participant','Anonymous')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TemplateType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.InvitationTokenHash).HasMaxLength(64);
        builder.Property(x => x.VotesPerParticipant).IsRequired();
        builder.Property(x => x.IsFeedbackLocked).IsRequired();
        builder.Property(x => x.IsReviewModeActive).IsRequired();
        builder.Property(x => x.ReviewFilter).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReviewFilterParticipantId);
        builder.Property(x => x.ReviewSpeakerParticipantId);
        builder.Property(x => x.IsFocusModeActive).IsRequired();
        builder.Property(x => x.FocusEntryKey).HasMaxLength(100);
        builder.Property(x => x.IceBreakerTopicIndex).IsRequired();
        builder.Property(x => x.IceBreakerSpeakerIndex).IsRequired();
        builder.Property(x => x.IceBreakerTurnOrder).HasMaxLength(4000);
        builder.HasOne(x => x.Team).WithMany(t => t.Retrospectives).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.InvitationTokenHash).IsUnique();
        builder.HasIndex(x => x.TeamId);
    }
}

public sealed class RetrospectiveParticipantConfiguration : IEntityTypeConfiguration<RetrospectiveParticipant>
{
    public void Configure(EntityTypeBuilder<RetrospectiveParticipant> builder)
    {
        builder.ToTable("RetrospectiveParticipants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsAnonymous).IsRequired();
        builder.Property(x => x.JoinedAt).IsRequired();
        builder.Property(x => x.LastSeenAt).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany(r => r.Participants).HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.RetrospectiveId, x.UserId })
            .IsUnique()
            .HasFilter("\"UserId\" IS NOT NULL");
    }
}

public sealed class RetrospectiveColumnConfiguration : IEntityTypeConfiguration<RetrospectiveColumn>
{
    public void Configure(EntityTypeBuilder<RetrospectiveColumn> builder)
    {
        builder.ToTable("RetrospectiveColumns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Position).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany(r => r.Columns).HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.RetrospectiveId, x.Position });
    }
}

public sealed class FeedbackItemConfiguration : IEntityTypeConfiguration<FeedbackItem>
{
    public void Configure(EntityTypeBuilder<FeedbackItem> builder)
    {
        builder.ToTable("FeedbackItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Content).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.ColumnId).IsRequired();
        builder.Property(x => x.IsAnonymous).IsRequired();
        builder.Property(x => x.IsPrivate).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany(r => r.FeedbackItems).HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Column).WithMany(c => c.FeedbackItems).HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Group).WithMany(g => g.FeedbackItems).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.RetrospectiveId);
        builder.HasIndex(x => x.ColumnId);
        builder.HasIndex(x => x.GroupId);
    }
}

public sealed class FeedbackDraftConfiguration : IEntityTypeConfiguration<FeedbackDraft>
{
    public void Configure(EntityTypeBuilder<FeedbackDraft> builder)
    {
        builder.ToTable("FeedbackDrafts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Content).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.ColumnId).IsRequired();
        builder.Property(x => x.IsAnonymous).IsRequired();
        builder.Property(x => x.IsPrivate).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany().HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Column).WithMany().HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RetrospectiveId, x.ParticipantId });
        builder.HasIndex(x => x.ColumnId);
    }
}

public sealed class FeedbackGroupConfiguration : IEntityTypeConfiguration<FeedbackGroup>
{
    public void Configure(EntityTypeBuilder<FeedbackGroup> builder)
    {
        builder.ToTable("FeedbackGroups");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ColumnId).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.HasOne(x => x.Retrospective).WithMany(r => r.FeedbackGroups).HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Column).WithMany().HasForeignKey(x => x.ColumnId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedByParticipant).WithMany().HasForeignKey(x => x.CreatedByParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.RetrospectiveId);
        builder.HasIndex(x => new { x.RetrospectiveId, x.ColumnId });
    }
}

public sealed class ReactionConfiguration : IEntityTypeConfiguration<Reaction>
{
    public void Configure(EntityTypeBuilder<Reaction> builder)
    {
        builder.ToTable("Reactions", table =>
            table.HasCheckConstraint("CK_Reactions_Type", "\"ReactionType\" IN ('ThumbsUp','Heart','Eyes','PartyPopper')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReactionType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.FeedbackItem).WithMany(f => f.Reactions).HasForeignKey(x => x.FeedbackItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FeedbackItemId, x.ParticipantId, x.ReactionType }).IsUnique();
    }
}

public sealed class VoteConfiguration : IEntityTypeConfiguration<Vote>
{
    public void Configure(EntityTypeBuilder<Vote> builder)
    {
        builder.ToTable("Votes");
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.FeedbackItem).WithMany(f => f.Votes).HasForeignKey(x => x.FeedbackItemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FeedbackItemId, x.ParticipantId }).IsUnique();
    }
}

public sealed class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.ToTable("ActionItems", table =>
            table.HasCheckConstraint("CK_ActionItems_Status", "\"Status\" IN ('Open','InProgress','Completed')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.Retrospective).WithMany(r => r.ActionItems).HasForeignKey(x => x.RetrospectiveId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.FeedbackItem).WithMany().HasForeignKey(x => x.FeedbackItemId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.AssignedToParticipant).WithMany().HasForeignKey(x => x.AssignedToParticipantId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.RetrospectiveId);
    }
}
