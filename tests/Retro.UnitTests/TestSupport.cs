using Microsoft.EntityFrameworkCore;
using Retro.Application.ActionItems.Dtos;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Models;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;
using Retro.Infrastructure.Persistence;

namespace Retro.UnitTests;

public sealed class TestDatabase : IDisposable
{
    public RetroDbContext Context { get; }

    public TestDatabase()
    {
        var options = new DbContextOptionsBuilder<RetroDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        Context = new RetroDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose() => Context.Dispose();
}

public sealed class RecordingNotifier : IRetrospectiveNotifier
{
    public List<(Guid RetrospectiveId, string EventType, object Payload)> Events { get; } = [];

    public Task ParticipantJoinedAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ParticipantJoined", participant);

    public Task ParticipantLeftAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ParticipantLeft", participant);

    public Task ColumnCreatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ColumnCreated", column);

    public Task ColumnUpdatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ColumnUpdated", column);

    public Task ColumnDeletedAsync(Guid retrospectiveId, ColumnDeletedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ColumnDeleted", payload);

    public Task ColumnsReorderedAsync(Guid retrospectiveId, IReadOnlyList<RetrospectiveColumnDto> columns, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ColumnsReordered", columns);

    public Task FeedbackCreatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackCreated", feedback);

    public Task FeedbackUpdatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackUpdated", feedback);

    public Task FeedbackDeletedAsync(Guid retrospectiveId, FeedbackDeletedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackDeleted", payload);

    public Task FeedbackGroupCreatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackGroupCreated", group);

    public Task FeedbackGroupUpdatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackGroupUpdated", group);

    public Task FeedbackGroupDeletedAsync(Guid retrospectiveId, FeedbackGroupDeletedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackGroupDeleted", payload);

    public Task FeedbackMovedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "FeedbackMoved", feedback);

    public Task ReactionAddedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ReactionAdded", payload);

    public Task ReactionRemovedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ReactionRemoved", payload);

    public Task VoteAddedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "VoteAdded", payload);

    public Task VoteRemovedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "VoteRemoved", payload);

    public Task ActionItemCreatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ActionItemCreated", actionItem);

    public Task ActionItemUpdatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ActionItemUpdated", actionItem);

    public Task ActionItemDeletedAsync(Guid retrospectiveId, ActionItemDeletedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ActionItemDeleted", payload);

    public Task RetrospectiveStatusChangedAsync(Guid retrospectiveId, RetrospectiveStatusChangedEvent payload, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "RetrospectiveStatusChanged", payload);

    public Task ReviewStateChangedAsync(Guid retrospectiveId, RetrospectiveReviewStateDto state, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "ReviewStateChanged", state);

    public Task IceBreakerStateChangedAsync(Guid retrospectiveId, RetrospectiveIceBreakerStateDto state, CancellationToken cancellationToken = default)
        => Record(retrospectiveId, "IceBreakerStateChanged", state);

    private Task Record(Guid retrospectiveId, string eventName, object payload)
    {
        Events.Add((retrospectiveId, eventName, payload));
        return Task.CompletedTask;
    }
}

public sealed class NoopRetroMetrics : IRetroMetrics
{
    public static readonly NoopRetroMetrics Instance = new();

    public void AuthSignedIn(string provider, bool isNewUser) { }

    public void WorkspaceCreated() { }

    public void WorkspaceMemberAdded() { }

    public void WorkspaceMemberRemoved() { }

    public void WorkspacePlanChanged(string plan) { }

    public void TeamCreated() { }

    public void TeamUpdated() { }

    public void TeamDeleted() { }

    public void RetrospectiveCreated() { }

    public void RetrospectiveStatusChanged(string status) { }

    public void InvitationGenerated() { }

    public void InvitationRevoked() { }

    public void ParticipantJoined(bool isFacilitator, bool isAnonymous) { }

    public void FeedbackCreated(bool isAnonymous) { }

    public void FeedbackUpdated() { }

    public void FeedbackDeleted() { }

    public void FeedbackMoved() { }

    public void FeedbackGrouped() { }

    public void FeedbackGroupCreated() { }

    public void FeedbackGroupUpdated() { }

    public void FeedbackGroupDeleted() { }

    public void ReactionAdded() { }

    public void ReactionRemoved() { }

    public void VoteAdded() { }

    public void VoteRemoved() { }

    public void ActionItemCreated() { }

    public void ActionItemUpdated() { }

    public void ActionItemDeleted() { }

    public void SummaryGenerated() { }

    public void ExportGenerated(string format) { }

    public void HttpRequestCompleted(string method, string endpoint, int statusCode, double durationMilliseconds) { }

    public void SignalRConnected() { }

    public void SignalRDisconnected() { }
}

public sealed class StubJwtTokenService : IJwtTokenService
{
    public IssuedToken CreateUserToken(Guid userId) => new($"user-token:{userId}", DateTimeOffset.UtcNow.AddHours(24));

    public string CreateParticipantToken(Guid participantId, Guid retrospectiveId, Guid? userId) => $"participant-token:{participantId}";
}

public sealed class StubGoogleTokenValidator : IGoogleTokenValidator
{
    public Result<GoogleUserInfo> NextResult { get; set; } = Result<GoogleUserInfo>.Failure("No Google user configured.", ResultError.Unauthorized);

    public int Calls { get; private set; }

    public Task<Result<GoogleUserInfo>> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(NextResult);
    }
}

public sealed record SeededRetro(
    User Facilitator,
    Workspace Workspace,
    Team Team,
    Retrospective Retrospective,
    RetrospectiveParticipant FacilitatorParticipant,
    IReadOnlyList<RetrospectiveColumn> Columns);

public static class TestData
{
    public static async Task<SeededRetro> CreateRetroAsync(
        TestDatabase database,
        RetrospectiveStatus status = RetrospectiveStatus.Collecting,
        WorkspacePlan plan = WorkspacePlan.Free,
        int votesPerParticipant = 3,
        RetrospectiveTemplate template = RetrospectiveTemplate.Classic)
    {
        var db = database.Context;
        var facilitator = new User("facilitator@test.local", "Facilitator", null, "Dev", "facilitator@test.local");
        var workspace = new Workspace("Test Workspace", facilitator.Id);
        if (plan == WorkspacePlan.Pro)
        {
            workspace.ChangePlan(WorkspacePlan.Pro);
        }

        var membership = new WorkspaceMember(workspace.Id, facilitator.Id, WorkspaceRole.Owner);
        var team = new Team(workspace.Id, "Test Team");
        var retrospective = new Retrospective(team.Id, "Sprint Test", template, facilitator.Id);
        retrospective.SetVotesPerParticipant(votesPerParticipant);

        if (status is RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing or RetrospectiveStatus.Completed)
        {
            retrospective.Start();
        }

        if (status is RetrospectiveStatus.Discussing or RetrospectiveStatus.Completed)
        {
            retrospective.MoveToDiscussion();
        }

        if (status == RetrospectiveStatus.Completed)
        {
            retrospective.Complete();
        }

        var participant = new RetrospectiveParticipant(retrospective.Id, facilitator.Id, "Facilitator", false);
        var columns = template
            .GetDefaultColumnTitles()
            .Select((title, index) => new RetrospectiveColumn(retrospective.Id, title, index))
            .ToList();

        await db.Users.AddAsync(facilitator);
        await db.Workspaces.AddAsync(workspace);
        await db.WorkspaceMembers.AddAsync(membership);
        await db.Teams.AddAsync(team);
        await db.Retrospectives.AddAsync(retrospective);
        await db.Participants.AddAsync(participant);
        await db.RetrospectiveColumns.AddRangeAsync(columns);
        await db.SaveChangesAsync();

        return new SeededRetro(facilitator, workspace, team, retrospective, participant, columns);
    }

    public static async Task<RetrospectiveParticipant> AddParticipantAsync(
        TestDatabase database,
        SeededRetro seeded,
        string displayName,
        bool isAnonymous,
        Guid? userId = null)
    {
        var participant = new RetrospectiveParticipant(seeded.Retrospective.Id, userId, displayName, isAnonymous);
        await database.Context.Participants.AddAsync(participant);
        await database.Context.SaveChangesAsync();
        return participant;
    }

    public static async Task<User> AddUserAsync(
        TestDatabase database,
        string email,
        string displayName,
        string provider = "Dev",
        string? providerId = null)
    {
        var user = new User(email, displayName, null, provider, providerId ?? email.ToLowerInvariant());
        await database.Context.Users.AddAsync(user);
        await database.Context.SaveChangesAsync();
        return user;
    }

    public static async Task<WorkspaceMember> AddWorkspaceMemberAsync(
        TestDatabase database,
        SeededRetro seeded,
        User user,
        WorkspaceRole role = WorkspaceRole.Member)
    {
        var membership = new WorkspaceMember(seeded.Workspace.Id, user.Id, role);
        await database.Context.WorkspaceMembers.AddAsync(membership);
        await database.Context.SaveChangesAsync();
        return membership;
    }

    public static CallerContext AsParticipant(SeededRetro seeded, RetrospectiveParticipant participant)
        => new(participant.UserId, participant.Id, seeded.Retrospective.Id);

    public static async Task<FeedbackItem> AddFeedbackAsync(
        TestDatabase database,
        SeededRetro seeded,
        RetrospectiveParticipant participant,
        string content,
        Guid columnId,
        bool isAnonymous = false,
        bool isPrivate = false)
    {
        var item = new FeedbackItem(seeded.Retrospective.Id, participant.Id, content, columnId, isAnonymous, isPrivate);
        await database.Context.FeedbackItems.AddAsync(item);
        await database.Context.SaveChangesAsync();
        return item;
    }

    public static async Task<FeedbackDraft> AddDraftAsync(
        TestDatabase database,
        SeededRetro seeded,
        RetrospectiveParticipant participant,
        string content,
        Guid? columnId = null,
        bool isAnonymous = false,
        bool isPrivate = false)
    {
        var draft = new FeedbackDraft(
            seeded.Retrospective.Id,
            participant.Id,
            columnId ?? seeded.Columns[0].Id,
            content,
            isAnonymous,
            isPrivate);
        await database.Context.FeedbackDrafts.AddAsync(draft);
        await database.Context.SaveChangesAsync();
        return draft;
    }

    public static async Task<FeedbackGroup> AddGroupAsync(
        TestDatabase database,
        SeededRetro seeded,
        string title,
        RetrospectiveParticipant? creator = null,
        Guid? columnId = null)
    {
        var group = new FeedbackGroup(
            seeded.Retrospective.Id,
            columnId ?? seeded.Columns[0].Id,
            title,
            (creator ?? seeded.FacilitatorParticipant).Id);
        await database.Context.FeedbackGroups.AddAsync(group);
        await database.Context.SaveChangesAsync();
        return group;
    }

    public static async Task<ActionItem> AddActionItemAsync(
        TestDatabase database,
        SeededRetro seeded,
        string description,
        Guid? feedbackItemId = null,
        Guid? assignedToParticipantId = null,
        DateOnly? dueDate = null)
    {
        var action = new ActionItem(seeded.Retrospective.Id, description, feedbackItemId, assignedToParticipantId, dueDate);
        await database.Context.ActionItems.AddAsync(action);
        await database.Context.SaveChangesAsync();
        return action;
    }
}
