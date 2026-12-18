using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Retrospectives.Services;

public class RetrospectiveServiceTests
{
    [Test]
    public async Task ListByTeam_ReturnsTeamRetrospectivesAndHidesMissingOrForeignTeams()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var success = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id);
        var missingTeam = await service.ListByTeamAsync(seeded.Facilitator.Id, Guid.NewGuid());
        var nonMember = await service.ListByTeamAsync(outsider.Id, seeded.Team.Id);

        // Assert
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Items, Has.Count.EqualTo(1));
        Assert.That(success.Data.Items[0].Title, Is.EqualTo("Sprint Test"));
        Assert.That(success.Data.Page, Is.EqualTo(1));
        Assert.That(success.Data.TotalCount, Is.EqualTo(1));
        Assert.That(missingTeam.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonMember.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task ListByTeam_PaginatesNewestFirstWithCountsAndValidation()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var db = database.Context;
        var now = DateTime.UtcNow;
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Note", seeded.Columns[0].Id);

        var seededEntry = await db.Retrospectives.FindAsync(seeded.Retrospective.Id);
        db.Entry(seededEntry!).Property(r => r.CreatedAt).CurrentValue = now.AddMinutes(-30);

        var titles = new[] { "Newest", "Second", "Third", "Oldest" };
        for (var i = 0; i < titles.Length; i++)
        {
            var retro = new Retrospective(seeded.Team.Id, titles[i], RetrospectiveTemplate.Classic, seeded.Facilitator.Id);
            await db.Retrospectives.AddAsync(retro);
            db.Entry(retro).Property(r => r.CreatedAt).CurrentValue = now.AddMinutes(-(i + 1));
        }

        await db.SaveChangesAsync();
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var firstPage = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 1, pageSize: 2);
        var lastPage = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 3, pageSize: 2);
        var invalidPage = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 0, pageSize: 10);
        var invalidSize = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 1, pageSize: 51);

        // Assert
        Assert.That(firstPage.IsSuccess, Is.True);
        Assert.That(firstPage.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Newest", "Second" }));
        Assert.That(firstPage.Data.Page, Is.EqualTo(1));
        Assert.That(firstPage.Data.PageSize, Is.EqualTo(2));
        Assert.That(firstPage.Data.TotalCount, Is.EqualTo(5));
        Assert.That(firstPage.Data.TotalPages, Is.EqualTo(3));
        Assert.That(firstPage.Data.HasPreviousPage, Is.False);
        Assert.That(firstPage.Data.HasNextPage, Is.True);
        Assert.That(lastPage.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Sprint Test" }));
        Assert.That(lastPage.Data.HasPreviousPage, Is.True);
        Assert.That(lastPage.Data.HasNextPage, Is.False);
        Assert.That(lastPage.Data.Items[0].FeedbackCount, Is.EqualTo(1));
        Assert.That(lastPage.Data.Items[0].ParticipantCount, Is.EqualTo(1));
        Assert.That(invalidPage.IsSuccess, Is.False);
        Assert.That(invalidSize.IsSuccess, Is.False);
    }

    [Test]
    public async Task ListByTeam_AppliesFreeHistoryCutoffBeforePaging()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var db = database.Context;
        var seededEntry = await db.Retrospectives.FindAsync(seeded.Retrospective.Id);
        db.Entry(seededEntry!).Property(r => r.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-45);
        var recent = new Retrospective(seeded.Team.Id, "Recent", RetrospectiveTemplate.Classic, seeded.Facilitator.Id);
        await db.Retrospectives.AddAsync(recent);
        await db.SaveChangesAsync();
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var free = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 1, pageSize: 10);
        var workspace = await db.Workspaces.FindAsync(seeded.Workspace.Id);
        workspace!.ChangePlan(WorkspacePlan.Pro);
        await db.SaveChangesAsync();
        var pro = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, page: 1, pageSize: 10);

        // Assert
        Assert.That(free.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Recent" }));
        Assert.That(free.Data.TotalCount, Is.EqualTo(1));
        Assert.That(pro.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Recent", "Sprint Test" }));
        Assert.That(pro.Data.TotalCount, Is.EqualTo(2));
    }

    [Test]
    public async Task ListByTeam_FiltersBySearchStatusAndDateRangeBeforePaging()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var db = database.Context;
        var now = DateTime.UtcNow;
        var seededEntry = await db.Retrospectives.FindAsync(seeded.Retrospective.Id);
        db.Entry(seededEntry!).Property(r => r.CreatedAt).CurrentValue = now.AddDays(-20);

        var draft = new Retrospective(seeded.Team.Id, "Sprint Planning", RetrospectiveTemplate.Classic, seeded.Facilitator.Id);
        await db.Retrospectives.AddAsync(draft);
        db.Entry(draft).Property(r => r.CreatedAt).CurrentValue = now.AddDays(-10);

        var release = new Retrospective(seeded.Team.Id, "Release Review", RetrospectiveTemplate.FourLs, seeded.Facilitator.Id);
        release.Start();
        release.MoveToDiscussion();
        release.Complete();
        await db.Retrospectives.AddAsync(release);
        db.Entry(release).Property(r => r.CreatedAt).CurrentValue = now.AddDays(-2);
        await db.SaveChangesAsync();
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var search = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, search: "SPRINT");
        var status = await service.ListByTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, status: RetrospectiveStatus.Draft);
        var fromRecent = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            from: DateOnly.FromDateTime(now.AddDays(-5)));
        var toOlder = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            to: DateOnly.FromDateTime(now.AddDays(-15)));
        var window = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            from: DateOnly.FromDateTime(now.AddDays(-11)),
            to: DateOnly.FromDateTime(now.AddDays(-5)));
        var combined = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            search: "review",
            status: RetrospectiveStatus.Completed,
            from: DateOnly.FromDateTime(now.AddDays(-5)));
        var noMatches = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            search: "sprint",
            status: RetrospectiveStatus.Completed);
        var invalidRange = await service.ListByTeamAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            from: DateOnly.FromDateTime(now),
            to: DateOnly.FromDateTime(now.AddDays(-1)));

        // Assert
        Assert.That(search.Data!.Items.Select(r => r.Title), Is.EquivalentTo(new[] { "Sprint Test", "Sprint Planning" }));
        Assert.That(search.Data.TotalCount, Is.EqualTo(2));
        Assert.That(status.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Sprint Planning" }));
        Assert.That(status.Data.TotalCount, Is.EqualTo(1));
        Assert.That(fromRecent.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Release Review" }));
        Assert.That(toOlder.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Sprint Test" }));
        Assert.That(window.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Sprint Planning" }));
        Assert.That(combined.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Release Review" }));
        Assert.That(combined.Data.TotalCount, Is.EqualTo(1));
        Assert.That(noMatches.Data!.Items, Is.Empty);
        Assert.That(noMatches.Data.TotalCount, Is.EqualTo(0));
        Assert.That(noMatches.Data.TotalPages, Is.EqualTo(0));
        Assert.That(invalidRange.IsSuccess, Is.False);
        Assert.That(invalidRange.Message, Does.Contain("start date"));
    }

    [Test]
    public async Task Create_ValidatesTitleTeamMembershipAndTemplatePlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var invalidTitle = await service.CreateAsync(seeded.Facilitator.Id, seeded.Team.Id, new CreateRetrospectiveRequest { Title = " " });
        var missingTeam = await service.CreateAsync(seeded.Facilitator.Id, Guid.NewGuid(), new CreateRetrospectiveRequest { Title = "Retro" });
        var nonMember = await service.CreateAsync(outsider.Id, seeded.Team.Id, new CreateRetrospectiveRequest { Title = "Retro" });
        var proTemplate = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            new CreateRetrospectiveRequest { Title = "Retro", TemplateType = RetrospectiveTemplate.FourLs });
        var success = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Team.Id,
            new CreateRetrospectiveRequest { Title = "New Retro", TemplateType = RetrospectiveTemplate.Classic });

        // Assert
        Assert.That(invalidTitle.IsSuccess, Is.False);
        Assert.That(missingTeam.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonMember.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(proTemplate.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("New Retro"));
        Assert.That(success.Data.TeamName, Is.EqualTo("Test Team"));
        Assert.That(success.Data.WorkspaceName, Is.EqualTo("Test Workspace"));
        Assert.That(await database.Context.Retrospectives.CountAsync(r => r.TeamId == seeded.Team.Id), Is.EqualTo(2));
        var createdRetro = await database.Context.Retrospectives.SingleAsync(r => r.Title == "New Retro");
        var columns = await database.Context.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == createdRetro.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();
        Assert.That(columns.Select(c => c.Title), Is.EqualTo(RetrospectiveTemplate.Classic.GetDefaultColumnTitles()));
        Assert.That(columns.Select(c => c.Position), Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public async Task GetAsync_ReturnsDetailAndDeniesForeignUser()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        await TestData.AddFeedbackAsync(database, seeded, guest, "Live note", seeded.Columns[0].Id, isAnonymous: true);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var success = await service.GetAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), seeded.Retrospective.Id);
        var denied = await service.GetAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.FeedbackCount, Is.EqualTo(1));
        Assert.That(success.Data.ParticipantCount, Is.EqualTo(2));
        Assert.That(success.Data.IsFacilitator, Is.True);
        Assert.That(success.Data.WorkspacePlan, Is.EqualTo(WorkspacePlan.Free));
        Assert.That(success.Data.Columns.Select(c => c.Title), Is.EqualTo(RetrospectiveTemplate.Classic.GetDefaultColumnTitles()));
        Assert.That(success.Data.Feedback![0].ColumnId, Is.EqualTo(seeded.Columns[0].Id));
        Assert.That(success.Data.Feedback![0].AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(success.Data.Feedback![0].AuthorParticipantId, Is.Null);
        Assert.That(success.Data.ReviewState.Active, Is.False);
        Assert.That(success.Data.ReviewState.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task Update_ValidatesFacilitatorTitleTemplateVotesAndMissingRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var guest = await TestData.AddUserAsync(database, "guest@test.local", "Guest");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var missing = await service.UpdateAsync(seeded.Facilitator.Id, Guid.NewGuid(), new UpdateRetrospectiveRequest { Title = "Renamed" });
        var nonFacilitator = await service.UpdateAsync(guest.Id, seeded.Retrospective.Id, new UpdateRetrospectiveRequest { Title = "Renamed" });
        var invalidTitle = await service.UpdateAsync(seeded.Facilitator.Id, seeded.Retrospective.Id, new UpdateRetrospectiveRequest { Title = " " });
        var proTemplate = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest { TemplateType = RetrospectiveTemplate.FourLs });
        var invalidVotes = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest { VotesPerParticipant = 0 });
        var success = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest
            {
                Title = "Renamed",
                TemplateType = RetrospectiveTemplate.Classic,
                VotesPerParticipant = 5
            });

        // Assert
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonFacilitator.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(invalidTitle.IsSuccess, Is.False);
        Assert.That(proTemplate.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(invalidVotes.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("Renamed"));
        Assert.That(success.Data.TemplateType, Is.EqualTo(RetrospectiveTemplate.Classic));
        Assert.That(success.Data.VotesPerParticipant, Is.EqualTo(5));
        var columns = await database.Context.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == seeded.Retrospective.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();
        Assert.That(columns.Select(c => c.Title), Is.EqualTo(RetrospectiveTemplate.Classic.GetDefaultColumnTitles()));
    }

    [Test]
    public async Task Update_TemplateChangeReplacesColumnsWithDefaults()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft, WorkspacePlan.Pro);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var result = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest { TemplateType = RetrospectiveTemplate.FourLs });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.TemplateType, Is.EqualTo(RetrospectiveTemplate.FourLs));
        var columns = await database.Context.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == seeded.Retrospective.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();
        Assert.That(columns.Select(c => c.Title), Is.EqualTo(RetrospectiveTemplate.FourLs.GetDefaultColumnTitles()));
        Assert.That(columns.Select(c => c.Id), Has.None.EqualTo(seeded.Columns[0].Id));
    }

    [Test]
    public async Task Update_NonDraftRetrospectiveRejectsRenameAndTemplateChange()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var rename = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest { Title = "Renamed" });
        var template = await service.UpdateAsync(
            seeded.Facilitator.Id,
            seeded.Retrospective.Id,
            new UpdateRetrospectiveRequest { TemplateType = RetrospectiveTemplate.StartStopContinue });

        // Assert
        Assert.That(rename.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(template.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Transitions_RequireFacilitatorAndValidStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var deniedStart = await service.StartAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);
        var start = await service.StartAsync(facilitator, seeded.Retrospective.Id);
        var discuss = await service.MoveToDiscussionAsync(facilitator, seeded.Retrospective.Id);
        var complete = await service.CompleteAsync(facilitator, seeded.Retrospective.Id);
        var invalidStart = await service.StartAsync(facilitator, seeded.Retrospective.Id);

        // Assert
        Assert.That(deniedStart.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(start.IsSuccess, Is.True);
        Assert.That(start.Data!.Status, Is.EqualTo(RetrospectiveStatus.Collecting));
        Assert.That(discuss.Data!.Status, Is.EqualTo(RetrospectiveStatus.Discussing));
        Assert.That(complete.Data!.Status, Is.EqualTo(RetrospectiveStatus.Completed));
        Assert.That(complete.Data.IsFeedbackLocked, Is.True);
        Assert.That(invalidStart.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(notifier.Events.Count(e => e.EventType == "RetrospectiveStatusChanged"), Is.EqualTo(3));
    }

    [Test]
    public async Task IceBreaker_RandomizesTurnsAndAdvancesTopicAndSpeaker()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var secondGuest = await TestData.AddParticipantAsync(database, seeded, "Second", isAnonymous: false);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var started = await service.StartIceBreakerAsync(facilitator, seeded.Retrospective.Id);
        var detail = await service.GetAsync(facilitator, seeded.Retrospective.Id);
        var state = detail.Data!.IceBreaker;
        var nextTopic = await service.NextIceBreakerTopicAsync(facilitator, seeded.Retrospective.Id);
        var nextSpeaker = await service.NextIceBreakerSpeakerAsync(facilitator, seeded.Retrospective.Id);
        var discussion = await service.MoveToDiscussionAsync(facilitator, seeded.Retrospective.Id);

        // Assert
        Assert.That(started.IsSuccess, Is.True);
        Assert.That(started.Data!.Status, Is.EqualTo(RetrospectiveStatus.IceBreaker));
        Assert.That(state.TurnOrder, Has.Count.EqualTo(3));
        Assert.That(
            state.TurnOrder,
            Is.EquivalentTo(new[] { seeded.FacilitatorParticipant.Id, guest.Id, secondGuest.Id }));
        Assert.That(state.CurrentSpeakerParticipantId, Is.EqualTo(state.TurnOrder[0]));
        Assert.That(state.Topic, Is.Not.Null.And.Not.Empty);
        var statusEvent = notifier.Events
            .First(e => e.EventType == "RetrospectiveStatusChanged")
            .Payload as RetrospectiveStatusChangedEvent;
        Assert.That(statusEvent!.IceBreaker.TurnOrder, Has.Count.EqualTo(3));
        Assert.That(nextTopic.Data!.Topic, Is.Not.EqualTo(state.Topic));
        Assert.That(nextSpeaker.Data!.CurrentSpeakerParticipantId, Is.EqualTo(state.TurnOrder[1]));
        Assert.That(notifier.Events.Count(e => e.EventType == "IceBreakerStateChanged"), Is.EqualTo(2));
        Assert.That(discussion.Data!.Status, Is.EqualTo(RetrospectiveStatus.Discussing));
    }

    [Test]
    public async Task IceBreaker_LateInvitationJoin_AppendsParticipantToTurnOrder()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        await service.StartIceBreakerAsync(facilitator, seeded.Retrospective.Id);
        var invitation = await service.GenerateInvitationAsync(facilitator, seeded.Retrospective.Id);

        // Act
        var joined = await service.JoinByInvitationAsync(
            new CallerContext(null, null, null),
            invitation.Data!.Token,
            new JoinRetrospectiveRequest { DisplayName = "Late Guest", IsAnonymous = false });
        var detail = await service.GetAsync(facilitator, seeded.Retrospective.Id);
        var nextSpeaker = await service.NextIceBreakerSpeakerAsync(facilitator, seeded.Retrospective.Id);

        // Assert
        Assert.That(joined.IsSuccess, Is.True);
        Assert.That(detail.Data!.IceBreaker.TurnOrder, Has.Count.EqualTo(2));
        Assert.That(detail.Data.IceBreaker.TurnOrder, Does.Contain(joined.Data!.ParticipantId));
        Assert.That(nextSpeaker.Data!.CurrentSpeakerParticipantId, Is.EqualTo(joined.Data.ParticipantId));
        Assert.That(notifier.Events.Any(e => e.EventType == "IceBreakerStateChanged"), Is.True);
    }

    [Test]
    public async Task IceBreaker_RequiresFacilitatorAndActiveStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var draft = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var collecting = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, collecting, "Guest", isAnonymous: false);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(collecting, collecting.FacilitatorParticipant);
        var guestCaller = TestData.AsParticipant(collecting, guest);

        // Act
        var deniedStart = await service.StartIceBreakerAsync(guestCaller, collecting.Retrospective.Id);
        var invalidStart = await service.StartIceBreakerAsync(
            TestData.AsParticipant(draft, draft.FacilitatorParticipant),
            draft.Retrospective.Id);
        var invalidTopic = await service.NextIceBreakerTopicAsync(facilitator, collecting.Retrospective.Id);
        var started = await service.StartIceBreakerAsync(facilitator, collecting.Retrospective.Id);
        var deniedNext = await service.NextIceBreakerSpeakerAsync(guestCaller, collecting.Retrospective.Id);

        // Assert
        Assert.That(deniedStart.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(invalidStart.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(invalidTopic.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(started.IsSuccess, Is.True);
        Assert.That(deniedNext.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task SetFeedbackLocked_RequiresFacilitatorAndRejectsCompletedRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var completed = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var denied = await service.SetFeedbackLockedAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id, true);
        var success = await service.SetFeedbackLockedAsync(facilitator, seeded.Retrospective.Id, true);
        var completedLock = await service.SetFeedbackLockedAsync(
            TestData.AsParticipant(completed, completed.FacilitatorParticipant),
            completed.Retrospective.Id,
            false);

        // Assert
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.IsFeedbackLocked, Is.True);
        Assert.That(completedLock.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(notifier.Events.Any(e => e.EventType == "RetrospectiveStatusChanged"), Is.True);
    }

    [Test]
    public async Task GetParticipants_ReturnsParticipantsForAccessibleRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var result = await service.GetParticipantsAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Has.Count.EqualTo(2));
        Assert.That(result.Data!.Any(p => p.Id == guest.Id && p.DisplayName == "Anonymous"), Is.True);
        Assert.That(result.Data!.Any(p => p.IsCurrentParticipant), Is.True);
    }

    [Test]
    public async Task GenerateInvitation_RequiresFacilitatorAndPersistsHash()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var denied = await service.GenerateInvitationAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);
        var generated = await service.GenerateInvitationAsync(facilitator, seeded.Retrospective.Id);
        var stored = await database.Context.Retrospectives.FindAsync(seeded.Retrospective.Id);

        // Assert
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(generated.IsSuccess, Is.True);
        Assert.That(generated.Data!.Token, Is.Not.Empty);
        Assert.That(generated.Data.ExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        Assert.That(stored!.InvitationTokenHash, Is.Not.Null);
    }

    [Test]
    public async Task RevokeInvitation_RequiresFacilitatorAndClearsToken()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        await service.GenerateInvitationAsync(facilitator, seeded.Retrospective.Id);

        // Act
        var denied = await service.RevokeInvitationAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);
        var revoked = await service.RevokeInvitationAsync(facilitator, seeded.Retrospective.Id);
        var stored = await database.Context.Retrospectives.FindAsync(seeded.Retrospective.Id);

        // Assert
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(revoked.IsSuccess, Is.True);
        Assert.That(stored!.InvitationTokenHash, Is.Null);
        Assert.That(stored.InvitationRevokedAt, Is.Not.Null);
    }

    [Test]
    public async Task GenerateInvitation_CompletedRetrospectiveReturnsConflict()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var result = await service.GenerateInvitationAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Join_RequiresAuthenticationMembershipAndActiveRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var service = CreateService(database, new RecordingNotifier());
        var request = new JoinRetrospectiveRequest { DisplayName = "Member", IsAnonymous = false };

        // Act
        var anonymous = await service.JoinAsync(CallerContext.Anonymous, seeded.Retrospective.Id, request);
        var missingRetro = await service.JoinAsync(new CallerContext(member.Id, null, null), Guid.NewGuid(), request);
        var nonMember = await service.JoinAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id, request);
        var draftGuest = await service.JoinAsync(new CallerContext(member.Id, null, null), seeded.Retrospective.Id, request);

        // Assert
        Assert.That(anonymous.Error, Is.EqualTo(ResultError.Unauthorized));
        Assert.That(missingRetro.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonMember.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(draftGuest.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Join_CreatesAndReusesParticipantForWorkspaceMember()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var service = CreateService(database, new RecordingNotifier());
        var caller = new CallerContext(member.Id, null, null);

        // Act
        var first = await service.JoinAsync(
            caller,
            seeded.Retrospective.Id,
            new JoinRetrospectiveRequest { DisplayName = "Custom Name", IsAnonymous = false });
        var second = await service.JoinAsync(
            caller,
            seeded.Retrospective.Id,
            new JoinRetrospectiveRequest { DisplayName = "Ignored", IsAnonymous = true });

        // Assert
        Assert.That(first.IsSuccess, Is.True);
        Assert.That(first.Data!.DisplayName, Is.EqualTo("Custom Name"));
        Assert.That(first.Data.IsFacilitator, Is.False);
        Assert.That(first.Data.Token, Is.EqualTo($"participant-token:{first.Data.ParticipantId}"));
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(second.Data!.ParticipantId, Is.EqualTo(first.Data.ParticipantId));
        Assert.That(await database.Context.Participants.CountAsync(p => p.RetrospectiveId == seeded.Retrospective.Id && p.UserId == member.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task JoinFacilitator_DraftRetrospective_ReturnsFacilitatorParticipant()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var result = await service.JoinAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id,
            new JoinRetrospectiveRequest { DisplayName = "Ignored", IsAnonymous = false });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.ParticipantId, Is.EqualTo(seeded.FacilitatorParticipant.Id));
        Assert.That(result.Data.IsFacilitator, Is.True);
    }

    [Test]
    public async Task Join_CompletedRetrospectiveReturnsConflict()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var result = await service.JoinAsync(
            new CallerContext(member.Id, null, null),
            seeded.Retrospective.Id,
            new JoinRetrospectiveRequest { DisplayName = "Member" });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task JoinByInvitation_CreatesAnonymousGuestAndValidatesToken()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var service = CreateService(database, new RecordingNotifier());
        var invitation = await service.GenerateInvitationAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);

        // Act
        var empty = await service.JoinByInvitationAsync(
            CallerContext.Anonymous,
            string.Empty,
            new JoinRetrospectiveRequest());
        var invalid = await service.JoinByInvitationAsync(
            CallerContext.Anonymous,
            "invalid-token",
            new JoinRetrospectiveRequest());
        var success = await service.JoinByInvitationAsync(
            CallerContext.Anonymous,
            invitation.Data!.Token,
            new JoinRetrospectiveRequest());

        // Assert
        Assert.That(empty.IsSuccess, Is.False);
        Assert.That(invalid.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.DisplayName, Is.EqualTo("Anonymous"));
        Assert.That(success.Data.IsAnonymous, Is.True);
        Assert.That(success.Data.IsFacilitator, Is.False);
        Assert.That(await database.Context.Participants.AnyAsync(p => p.Id == success.Data.ParticipantId && p.UserId == null), Is.True);
    }

    [Test]
    public async Task JoinByInvitation_AuthenticatedMemberCreatesOrReusesParticipant()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var service = CreateService(database, new RecordingNotifier());
        var invitation = await service.GenerateInvitationAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);
        var caller = new CallerContext(member.Id, null, null);

        // Act
        var first = await service.JoinByInvitationAsync(
            caller,
            invitation.Data!.Token,
            new JoinRetrospectiveRequest { DisplayName = "Member Override", IsAnonymous = false });
        var second = await service.JoinByInvitationAsync(
            caller,
            invitation.Data.Token,
            new JoinRetrospectiveRequest { DisplayName = "Ignored", IsAnonymous = true });

        // Assert
        Assert.That(first.IsSuccess, Is.True);
        Assert.That(first.Data!.DisplayName, Is.EqualTo("Member Override"));
        Assert.That(second.Data!.ParticipantId, Is.EqualTo(first.Data.ParticipantId));
        Assert.That(await database.Context.Participants.CountAsync(p => p.RetrospectiveId == seeded.Retrospective.Id && p.UserId == member.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task JoinByInvitation_RejectsDraftRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var service = CreateService(database, new RecordingNotifier());
        var invitation = await service.GenerateInvitationAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);

        // Act
        var result = await service.JoinByInvitationAsync(
            CallerContext.Anonymous,
            invitation.Data!.Token,
            new JoinRetrospectiveRequest());

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task CanAccess_DelegatesToAccessPolicy()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var allowed = await service.CanAccessAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), seeded.Retrospective.Id);
        var denied = await service.CanAccessAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(allowed.IsSuccess, Is.True);
        Assert.That(allowed.Data, Is.True);
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task Join_OnFreePlan_BlocksNewParticipantsAtEightButAllowsExisting()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        for (var i = 0; i < 7; i++)
        {
            await TestData.AddParticipantAsync(database, seeded, $"Guest {i}", isAnonymous: i % 2 == 0);
        }

        var newUser = await TestData.AddUserAsync(database, "newmember@test.local", "New Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, newUser);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var invitation = await service.GenerateInvitationAsync(facilitator, seeded.Retrospective.Id);

        // Act
        var newMemberBlocked = await service.JoinAsync(
            new CallerContext(newUser.Id, null, null),
            seeded.Retrospective.Id,
            new JoinRetrospectiveRequest { DisplayName = "New Member", IsAnonymous = false });
        var guestBlocked = await service.JoinByInvitationAsync(
            new CallerContext(null, null, null),
            invitation.Data!.Token,
            new JoinRetrospectiveRequest { DisplayName = "Late Guest", IsAnonymous = true });
        var existingAllowed = await service.JoinByInvitationAsync(
            facilitator,
            invitation.Data.Token,
            new JoinRetrospectiveRequest { DisplayName = "Facilitator", IsAnonymous = false });

        // Assert
        Assert.That(newMemberBlocked.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(newMemberBlocked.Message, Does.Contain("8 participants"));
        Assert.That(guestBlocked.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(existingAllowed.IsSuccess, Is.True);
        Assert.That(await database.Context.Participants.CountAsync(p => p.RetrospectiveId == seeded.Retrospective.Id), Is.EqualTo(8));
    }

    [Test]
    public async Task SetReviewState_RequiresFacilitatorDiscussionAndValidParticipants()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guestUser = await TestData.AddUserAsync(database, "guest@test.local", "Guest");
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false, userId: guestUser.Id);
        var anonymous = await TestData.AddParticipantAsync(database, seeded, "Anon", isAnonymous: true);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var denied = await service.SetReviewStateAsync(
            TestData.AsParticipant(seeded, guest),
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true });
        var missingFilter = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.Participant });
        var anonymousFilter = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.Participant, FilterParticipantId = anonymous.Id });
        var anonymousSpeaker = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.All, SpeakerParticipantId = anonymous.Id });
        var filtered = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.Participant, FilterParticipantId = guest.Id });
        var speaker = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.All, SpeakerParticipantId = guest.Id });
        var missingFocusKey = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.All, FocusActive = true });
        var focus = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest
            {
                Active = true,
                Filter = ReviewFilterType.All,
                SpeakerParticipantId = guest.Id,
                FocusActive = true,
                FocusEntryKey = "group:focus-test"
            });
        var focusExit = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest
            {
                Active = true,
                Filter = ReviewFilterType.All,
                SpeakerParticipantId = guest.Id,
                FocusActive = false
            });
        var reset = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = false, Filter = ReviewFilterType.Anonymous });

        // Assert
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(missingFilter.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(anonymousFilter.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(anonymousSpeaker.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(filtered.IsSuccess, Is.True);
        Assert.That(filtered.Data!.Active, Is.True);
        Assert.That(filtered.Data.Filter, Is.EqualTo(ReviewFilterType.Participant));
        Assert.That(filtered.Data.FilterParticipantId, Is.EqualTo(guest.Id));
        Assert.That(speaker.Data!.SpeakerParticipantId, Is.EqualTo(guest.Id));
        Assert.That(speaker.Data.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(speaker.Data.FilterParticipantId, Is.Null);
        Assert.That(missingFocusKey.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(focus.IsSuccess, Is.True);
        Assert.That(focus.Data!.FocusActive, Is.True);
        Assert.That(focus.Data.FocusEntryKey, Is.EqualTo("group:focus-test"));
        Assert.That(focusExit.Data!.FocusActive, Is.False);
        Assert.That(focusExit.Data.FocusEntryKey, Is.Null);
        Assert.That(reset.Data!.Active, Is.False);
        Assert.That(reset.Data.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(reset.Data.FilterParticipantId, Is.Null);
        Assert.That(reset.Data.SpeakerParticipantId, Is.Null);
        Assert.That(reset.Data.FocusActive, Is.False);
        Assert.That(reset.Data.FocusEntryKey, Is.Null);
        Assert.That(notifier.Events.Count(e => e.EventType == "ReviewStateChanged"), Is.EqualTo(5));
        var saved = await database.Context.Retrospectives.AsNoTracking().SingleAsync(r => r.Id == seeded.Retrospective.Id);
        Assert.That(saved.IsReviewModeActive, Is.False);
    }

    [Test]
    public async Task SetReviewState_RejectsBeforeDiscussion()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var result = await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest { Active = true });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Complete_ClearsReviewState()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        await service.SetReviewStateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new UpdateReviewStateRequest
            {
                Active = true,
                Filter = ReviewFilterType.All,
                FocusActive = true,
                FocusEntryKey = "card:focus-test"
            });

        // Act
        var completed = await service.CompleteAsync(facilitator, seeded.Retrospective.Id);
        var detail = await service.GetAsync(facilitator, seeded.Retrospective.Id);

        // Assert
        Assert.That(completed.IsSuccess, Is.True);
        Assert.That(detail.Data!.ReviewState.Active, Is.False);
        Assert.That(detail.Data.ReviewState.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(detail.Data.ReviewState.FilterParticipantId, Is.Null);
        Assert.That(detail.Data.ReviewState.SpeakerParticipantId, Is.Null);
        Assert.That(detail.Data.ReviewState.FocusActive, Is.False);
        Assert.That(detail.Data.ReviewState.FocusEntryKey, Is.Null);
    }

    private static RetrospectiveService CreateService(TestDatabase database, RecordingNotifier notifier)
    {
        var planService = new PlanService(database.Context);
        var accessPolicy = new RetrospectiveAccessPolicy(database.Context);
        return new RetrospectiveService(
            database.Context,
            planService,
            accessPolicy,
            new StubJwtTokenService(),
            notifier,
            new NoopTeamNotificationService(),
            NullLogger<RetrospectiveService>.Instance,
            NoopRetroMetrics.Instance);
    }

    private sealed class NoopTeamNotificationService : Retro.Application.Notifications.Interfaces.ITeamNotificationService
    {
        public Task<int> EnqueueSessionStartedNotificationsAsync(Guid retrospectiveId, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<int> EnqueueSummarySharedNotificationsAsync(
            Guid retrospectiveId,
            IReadOnlyCollection<Guid> teamIds,
            Guid sharedByUserId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }
}
