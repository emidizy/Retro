using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Feedback.Services;

public class FeedbackServiceTests
{
    [Test]
    public async Task Create_AnonymousFeedbackHidesAuthor()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.CreateAsync(
            TestData.AsParticipant(seeded, guest),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest { Content = "Anonymous note", ColumnId = seeded.Columns[0].Id, IsAnonymous = true });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(result.Data.IsAnonymous, Is.True);
        Assert.That(result.Data.IsOwn, Is.True);
    }

    [Test]
    public async Task Create_NamedFeedbackShowsAuthorAndBroadcasts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var result = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest { Content = "Named note", ColumnId = seeded.Columns[0].Id, IsAnonymous = false });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.AuthorDisplayName, Is.EqualTo("Facilitator"));
        Assert.That(notifier.Events, Has.Count.EqualTo(1));
        Assert.That(notifier.Events[0].EventType, Is.EqualTo("FeedbackCreated"));
    }

    [Test]
    public async Task Create_RejectsColumnOutsideRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            RetrospectiveStatus.Collecting,
            Retro.Domain.Workspaces.Enums.WorkspacePlan.Pro,
            template: RetrospectiveTemplate.StartStopContinue);
        var other = await TestData.CreateRetroAsync(database);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var invalid = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest { Content = "Wrong tab", ColumnId = other.Columns[0].Id });
        var valid = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest { Content = "Start doing this", ColumnId = seeded.Columns[0].Id });

        // Assert
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(invalid.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(valid.IsSuccess, Is.True);
        Assert.That(valid.Data!.ColumnId, Is.EqualTo(seeded.Columns[0].Id));
    }

    [Test]
    public async Task Create_DuplicateContentBySameParticipant_IsRejected()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var request = new CreateFeedbackRequest { Content = "Same note", ColumnId = seeded.Columns[2].Id };

        // Act
        var first = await service.CreateAsync(caller, seeded.Retrospective.Id, request);
        var second = await service.CreateAsync(caller, seeded.Retrospective.Id, request);

        // Assert
        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.False);
        Assert.That(second.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Update_OnlyAuthorCanEdit()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Original", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var byOther = await service.UpdateAsync(
            TestData.AsParticipant(seeded, guest),
            item.Id,
            new UpdateFeedbackRequest { Content = "Hijacked", IsAnonymous = false });
        var byAuthor = await service.UpdateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new UpdateFeedbackRequest { Content = "Edited", IsAnonymous = true });

        // Assert
        Assert.That(byOther.IsSuccess, Is.False);
        Assert.That(byOther.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(byAuthor.IsSuccess, Is.True);
        Assert.That(byAuthor.Data!.Content, Is.EqualTo("Edited"));
        Assert.That(byAuthor.Data.AuthorDisplayName, Is.EqualTo("Anonymous"));
    }

    [Test]
    public async Task Delete_FacilitatorCanModerateOthersFeedback()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var item = await TestData.AddFeedbackAsync(database, seeded, guest, "Guest note", seeded.Columns[1].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.DeleteAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), item.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await database.Context.FeedbackItems.AnyAsync(f => f.Id == item.Id), Is.False);
    }

    [Test]
    public async Task Create_RejectedWhenLockedOrCompleted()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var request = new CreateFeedbackRequest { Content = "Note", ColumnId = seeded.Columns[2].Id };
        seeded.Retrospective.SetFeedbackLocked(true);
        await database.Context.SaveChangesAsync();

        // Act
        var locked = await service.CreateAsync(caller, seeded.Retrospective.Id, request);

        // Assert
        Assert.That(locked.IsSuccess, Is.False);
        Assert.That(locked.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Create_CompletedRetrospectiveIsReadOnly()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest { Content = "Late note", ColumnId = seeded.Columns[0].Id });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task GetFeedback_ReturnsItemsForParticipant()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Existing note", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GetFeedbackAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Has.Count.EqualTo(1));
        Assert.That(result.Data![0].Content, Is.EqualTo("Existing note"));
        Assert.That(result.Data[0].IsOwn, Is.True);
    }

    [Test]
    public async Task Move_ChangesColumnAndGroupAndBroadcasts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var group = await TestData.AddGroupAsync(database, seeded, "Process", columnId: seeded.Columns[1].Id);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Move me", seeded.Columns[0].Id);
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new MoveFeedbackRequest { ColumnId = seeded.Columns[1].Id, GroupId = group.Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.ColumnId, Is.EqualTo(seeded.Columns[1].Id));
        Assert.That(result.Data.GroupId, Is.EqualTo(group.Id));
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackMoved"), Is.True);
    }

    [Test]
    public async Task Move_ToAnotherTabUngroupsCard()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var group = await TestData.AddGroupAsync(database, seeded, "Process", columnId: seeded.Columns[0].Id);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Grouped", seeded.Columns[0].Id);
        item.AssignGroup(group.Id);
        await database.Context.SaveChangesAsync();
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new MoveFeedbackRequest { ColumnId = seeded.Columns[1].Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.ColumnId, Is.EqualTo(seeded.Columns[1].Id));
        Assert.That(result.Data.GroupId, Is.Null);
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == group.Id), Is.False);
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupDeleted"), Is.True);
    }

    [Test]
    public async Task Move_RemovingOneCardFromPairDissolvesStack()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var group = await TestData.AddGroupAsync(database, seeded, "Pair", columnId: seeded.Columns[0].Id);
        var first = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "First", seeded.Columns[0].Id);
        var second = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Second", seeded.Columns[0].Id);
        first.AssignGroup(group.Id);
        second.AssignGroup(group.Id);
        await database.Context.SaveChangesAsync();
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            first.Id,
            new MoveFeedbackRequest { ColumnId = seeded.Columns[1].Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.GroupId, Is.Null);
        Assert.That((await database.Context.FeedbackItems.FindAsync(first.Id))!.GroupId, Is.Null);
        Assert.That((await database.Context.FeedbackItems.FindAsync(second.Id))!.GroupId, Is.Null);
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == group.Id), Is.False);
        Assert.That(notifier.Events.Count(e => e.EventType == "FeedbackMoved"), Is.EqualTo(2));
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupDeleted"), Is.True);
    }

    [Test]
    public async Task Move_RejectsGroupFromAnotherTab()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var group = await TestData.AddGroupAsync(database, seeded, "Process", columnId: seeded.Columns[0].Id);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Move me", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new MoveFeedbackRequest { ColumnId = seeded.Columns[1].Id, GroupId = group.Id });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Invalid));
    }

    [Test]
    public async Task Move_RejectsColumnOutsideRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var other = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Move me", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new MoveFeedbackRequest { ColumnId = other.Columns[0].Id });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task Move_RequiresDiscussionStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Move me", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.MoveAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new MoveFeedbackRequest { ColumnId = seeded.Columns[1].Id });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Create_PrivateFeedbackStoresFlag()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var result = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackRequest
            {
                Content = "Private from the start",
                ColumnId = seeded.Columns[0].Id,
                IsPrivate = true
            });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.IsPrivate, Is.True);
        Assert.That(((FeedbackDto)notifier.Events.Single(e => e.EventType == "FeedbackCreated").Payload).IsPrivate, Is.True);
        Assert.That((await database.Context.FeedbackItems.FindAsync(result.Data.Id))!.IsPrivate, Is.True);
    }

    [Test]
    public async Task SetPrivacy_OnlyAuthorCanToggleAndBroadcastsUpdate()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Keep me private", seeded.Columns[0].Id);
        var notifier = new RecordingNotifier();
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);

        // Act
        var forbidden = await service.SetPrivacyAsync(
            TestData.AsParticipant(seeded, guest),
            item.Id,
            new SetFeedbackPrivacyRequest { IsPrivate = true });
        var markedPrivate = await service.SetPrivacyAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new SetFeedbackPrivacyRequest { IsPrivate = true });
        var madePublic = await service.SetPrivacyAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new SetFeedbackPrivacyRequest { IsPrivate = false });
        var missing = await service.SetPrivacyAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            Guid.NewGuid(),
            new SetFeedbackPrivacyRequest { IsPrivate = true });

        // Assert
        Assert.That(forbidden.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(markedPrivate.IsSuccess, Is.True);
        Assert.That(markedPrivate.Data!.IsPrivate, Is.True);
        Assert.That(madePublic.IsSuccess, Is.True);
        Assert.That(madePublic.Data!.IsPrivate, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        var updatedEvents = notifier.Events.Where(e => e.EventType == "FeedbackUpdated").ToList();
        Assert.That(updatedEvents, Has.Count.EqualTo(2));
        Assert.That(((FeedbackDto)updatedEvents[0].Payload).IsPrivate, Is.True);
        Assert.That(((FeedbackDto)updatedEvents[1].Payload).IsPrivate, Is.False);
    }

    [Test]
    public async Task SetPrivacy_CompletedRetrospectiveIsReadOnly()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Final note", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.SetPrivacyAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            item.Id,
            new SetFeedbackPrivacyRequest { IsPrivate = true });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That((await database.Context.FeedbackItems.FindAsync(item.Id))!.IsPrivate, Is.False);
    }

    [Test]
    public async Task Delete_NonAuthorParticipantIsForbidden()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Protected", seeded.Columns[0].Id);
        var service = new FeedbackService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);

        // Act
        var result = await service.DeleteAsync(TestData.AsParticipant(seeded, guest), item.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(await database.Context.FeedbackItems.AnyAsync(f => f.Id == item.Id), Is.True);
    }
}
