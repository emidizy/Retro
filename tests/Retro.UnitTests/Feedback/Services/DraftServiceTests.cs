using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Feedback.Services;

public class DraftServiceTests
{
    [Test]
    public async Task List_ReturnsOnlyTheCallersDrafts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var facilitatorDraft = await TestData.AddDraftAsync(database, seeded, seeded.FacilitatorParticipant, "Facilitator draft");
        var guestDraft = await TestData.AddDraftAsync(database, seeded, guest, "Guest draft");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var facilitatorResult = await service.ListAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), seeded.Retrospective.Id);
        var guestResult = await service.ListAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var denied = await service.ListAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(facilitatorResult.IsSuccess, Is.True);
        Assert.That(facilitatorResult.Data!.Select(d => d.Id), Is.EqualTo(new[] { facilitatorDraft.Id }));
        Assert.That(guestResult.IsSuccess, Is.True);
        Assert.That(guestResult.Data!.Select(d => d.Id), Is.EqualTo(new[] { guestDraft.Id }));
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task Create_ValidatesStageContentColumnAndAnonymity()
    {
        // Arrange
        using var database = new TestDatabase();
        var draftSeeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Draft);
        var collectingSeeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var otherSeeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var anonymousGuest = await TestData.AddParticipantAsync(database, collectingSeeded, "Guest", isAnonymous: true);
        var facilitator = TestData.AsParticipant(collectingSeeded, collectingSeeded.FacilitatorParticipant);
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var draftStage = await service.CreateAsync(
            TestData.AsParticipant(draftSeeded, draftSeeded.FacilitatorParticipant),
            draftSeeded.Retrospective.Id,
            new CreateDraftRequest { Content = "Early", ColumnId = draftSeeded.Columns[0].Id });
        var blank = await service.CreateAsync(
            facilitator,
            collectingSeeded.Retrospective.Id,
            new CreateDraftRequest { Content = " ", ColumnId = collectingSeeded.Columns[0].Id });
        var tooLong = await service.CreateAsync(
            facilitator,
            collectingSeeded.Retrospective.Id,
            new CreateDraftRequest { Content = new string('a', 2001), ColumnId = collectingSeeded.Columns[0].Id });
        var foreignColumn = await service.CreateAsync(
            facilitator,
            collectingSeeded.Retrospective.Id,
            new CreateDraftRequest { Content = "Wrong tab", ColumnId = otherSeeded.Columns[0].Id });
        var anonymous = await service.CreateAsync(
            TestData.AsParticipant(collectingSeeded, anonymousGuest),
            collectingSeeded.Retrospective.Id,
            new CreateDraftRequest
            {
                Content = "  Private idea  ",
                ColumnId = collectingSeeded.Columns[1].Id,
                IsAnonymous = false
            });

        // Assert
        Assert.That(draftStage.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(blank.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(tooLong.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(foreignColumn.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(anonymous.IsSuccess, Is.True);
        Assert.That(anonymous.Data!.Content, Is.EqualTo("Private idea"));
        Assert.That(anonymous.Data.ColumnId, Is.EqualTo(collectingSeeded.Columns[1].Id));
        Assert.That(anonymous.Data.IsAnonymous, Is.True);
    }

    [Test]
    public async Task Drafts_CanBeCreatedAndEditedWhileFeedbackIsLocked()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        seeded.Retrospective.SetFeedbackLocked(true);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database, new RecordingNotifier());
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var created = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateDraftRequest { Content = "Locked draft", ColumnId = seeded.Columns[0].Id });
        var updated = await service.UpdateAsync(
            caller,
            created.Data!.Id,
            new UpdateDraftRequest { Content = "Edited locked draft", ColumnId = seeded.Columns[1].Id });
        var published = await service.PublishAsync(caller, created.Data.Id);

        // Assert
        Assert.That(created.IsSuccess, Is.True);
        Assert.That(updated.IsSuccess, Is.True);
        Assert.That(updated.Data!.Content, Is.EqualTo("Edited locked draft"));
        Assert.That(published.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(published.Message, Does.Contain("locked"));
    }

    [Test]
    public async Task Update_RequiresAuthorAndValidatesContentColumnAndSession()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var otherSeeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var draft = await TestData.AddDraftAsync(database, seeded, seeded.FacilitatorParticipant, "Original");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var forbidden = await service.UpdateAsync(
            TestData.AsParticipant(seeded, guest),
            draft.Id,
            new UpdateDraftRequest { Content = "Hijacked", ColumnId = seeded.Columns[0].Id });
        var blank = await service.UpdateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            draft.Id,
            new UpdateDraftRequest { Content = " ", ColumnId = seeded.Columns[0].Id });
        var foreignColumn = await service.UpdateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            draft.Id,
            new UpdateDraftRequest { Content = "Updated", ColumnId = otherSeeded.Columns[0].Id });
        var updated = await service.UpdateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            draft.Id,
            new UpdateDraftRequest
            {
                Content = "  Updated draft  ",
                ColumnId = seeded.Columns[2].Id,
                IsAnonymous = true
            });
        var missing = await service.UpdateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            Guid.NewGuid(),
            new UpdateDraftRequest { Content = "Missing", ColumnId = seeded.Columns[0].Id });

        // Assert
        Assert.That(forbidden.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(blank.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(foreignColumn.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(updated.IsSuccess, Is.True);
        Assert.That(updated.Data!.Content, Is.EqualTo("Updated draft"));
        Assert.That(updated.Data.ColumnId, Is.EqualTo(seeded.Columns[2].Id));
        Assert.That(updated.Data.IsAnonymous, Is.True);
        Assert.That(updated.Data.UpdatedAt, Is.Not.Null);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task Delete_RequiresAuthorAndActiveSession()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var draft = await TestData.AddDraftAsync(database, seeded, seeded.FacilitatorParticipant, "Private");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var forbidden = await service.DeleteAsync(TestData.AsParticipant(seeded, guest), draft.Id);
        var deleted = await service.DeleteAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), draft.Id);
        var missing = await service.DeleteAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), Guid.NewGuid());

        // Assert
        Assert.That(forbidden.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(deleted.IsSuccess, Is.True);
        Assert.That(await database.Context.FeedbackDrafts.AnyAsync(d => d.Id == draft.Id), Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task Publish_CreatesFeedbackRemovesDraftAndBroadcasts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var draft = await TestData.AddDraftAsync(
            database,
            seeded,
            guest,
            "Publish me",
            seeded.Columns[1].Id,
            isAnonymous: true);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);

        // Act
        var result = await service.PublishAsync(TestData.AsParticipant(seeded, guest), draft.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Content, Is.EqualTo("Publish me"));
        Assert.That(result.Data.ColumnId, Is.EqualTo(seeded.Columns[1].Id));
        Assert.That(result.Data.IsAnonymous, Is.True);
        Assert.That(result.Data.AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(await database.Context.FeedbackDrafts.AnyAsync(d => d.Id == draft.Id), Is.False);
        Assert.That(await database.Context.FeedbackItems.AnyAsync(f => f.Id == result.Data.Id), Is.True);
        var createdEvent = notifier.Events.Single(e => e.EventType == "FeedbackCreated");
        Assert.That(((FeedbackDto)createdEvent.Payload).Content, Is.EqualTo("Publish me"));
        Assert.That(notifier.Events.Select(e => e.EventType), Is.EqualTo(new[] { "FeedbackCreated" }));
    }

    [Test]
    public async Task Publish_RequiresAuthorAndRejectsDuplicateContent()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        await TestData.AddFeedbackAsync(database, seeded, guest, "Already posted", seeded.Columns[0].Id);
        var duplicateDraft = await TestData.AddDraftAsync(database, seeded, guest, "  already posted  ");
        var facilitatorDraft = await TestData.AddDraftAsync(database, seeded, seeded.FacilitatorParticipant, "Facilitator only");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var forbidden = await service.PublishAsync(TestData.AsParticipant(seeded, guest), facilitatorDraft.Id);
        var duplicate = await service.PublishAsync(TestData.AsParticipant(seeded, guest), duplicateDraft.Id);
        var missing = await service.PublishAsync(TestData.AsParticipant(seeded, guest), Guid.NewGuid());

        // Assert
        Assert.That(forbidden.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(duplicate.Message, Does.Contain("already"));
        Assert.That(await database.Context.FeedbackDrafts.AnyAsync(d => d.Id == duplicateDraft.Id), Is.True);
        Assert.That(await database.Context.FeedbackDrafts.AnyAsync(d => d.Id == facilitatorDraft.Id), Is.True);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task CompletedRetrospective_LeavesDraftsReadableButReadOnly()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        var draft = await TestData.AddDraftAsync(database, seeded, seeded.FacilitatorParticipant, "Finished draft");
        var service = CreateService(database, new RecordingNotifier());
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var listed = await service.ListAsync(caller, seeded.Retrospective.Id);
        var created = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateDraftRequest { Content = "Late draft", ColumnId = seeded.Columns[0].Id });
        var updated = await service.UpdateAsync(
            caller,
            draft.Id,
            new UpdateDraftRequest { Content = "Late edit", ColumnId = seeded.Columns[0].Id });
        var deleted = await service.DeleteAsync(caller, draft.Id);
        var published = await service.PublishAsync(caller, draft.Id);

        // Assert
        Assert.That(listed.IsSuccess, Is.True);
        Assert.That(listed.Data!.Select(d => d.Id), Is.EqualTo(new[] { draft.Id }));
        Assert.That(created.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(updated.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(deleted.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(published.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(await database.Context.FeedbackDrafts.AnyAsync(d => d.Id == draft.Id), Is.True);
    }

    private static DraftService CreateService(TestDatabase database, RecordingNotifier notifier)
        => new(
            database.Context,
            new RetrospectiveAccessPolicy(database.Context),
            notifier,
            NoopRetroMetrics.Instance);
}
