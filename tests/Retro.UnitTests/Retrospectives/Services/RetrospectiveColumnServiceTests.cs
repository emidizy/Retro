using Microsoft.EntityFrameworkCore;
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

public class RetrospectiveColumnServiceTests
{
    [Test]
    public async Task CreateRenameDelete_ManageCustomColumnsAndBroadcast()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var created = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = "  Highlights  " });
        var renamed = await service.RenameAsync(
            facilitator,
            created.Data!.Id,
            new UpdateColumnRequest { Title = "Shout-outs" });
        var deleted = await service.DeleteAsync(facilitator, created.Data.Id);

        // Assert
        Assert.That(created.IsSuccess, Is.True);
        Assert.That(created.Data.Title, Is.EqualTo("Highlights"));
        Assert.That(created.Data.Position, Is.EqualTo(3));
        Assert.That(renamed.IsSuccess, Is.True);
        Assert.That(renamed.Data!.Title, Is.EqualTo("Shout-outs"));
        Assert.That(deleted.IsSuccess, Is.True);
        Assert.That(await database.Context.RetrospectiveColumns.AnyAsync(c => c.Id == created.Data.Id), Is.False);
        Assert.That(
            notifier.Events.Select(e => e.EventType),
            Is.EqualTo(new[] { "ColumnCreated", "ColumnUpdated", "ColumnDeleted" }));
        var deletedEvent = notifier.Events.Single(e => e.EventType == "ColumnDeleted").Payload as ColumnDeletedEvent;
        Assert.That(deletedEvent!.ColumnId, Is.EqualTo(created.Data.Id));
        Assert.That(deletedEvent.RetrospectiveId, Is.EqualTo(seeded.Retrospective.Id));
    }

    [Test]
    public async Task Mutations_RequireProPlanAndFacilitator()
    {
        // Arrange
        using var freeDatabase = new TestDatabase();
        var freeSeeded = await TestData.CreateRetroAsync(freeDatabase, RetrospectiveStatus.Collecting, WorkspacePlan.Free);
        var freeService = CreateService(freeDatabase, new RecordingNotifier());
        var freeFacilitator = TestData.AsParticipant(freeSeeded, freeSeeded.FacilitatorParticipant);

        using var proDatabase = new TestDatabase();
        var proSeeded = await TestData.CreateRetroAsync(proDatabase, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var proService = CreateService(proDatabase, new RecordingNotifier());
        var guest = await TestData.AddParticipantAsync(proDatabase, proSeeded, "Guest", isAnonymous: false);
        var guestCaller = TestData.AsParticipant(proSeeded, guest);

        // Act
        var freeCreate = await freeService.CreateAsync(
            freeFacilitator,
            freeSeeded.Retrospective.Id,
            new CreateColumnRequest { Title = "Custom" });
        var freeRename = await freeService.RenameAsync(
            freeFacilitator,
            freeSeeded.Columns[0].Id,
            new UpdateColumnRequest { Title = "Renamed" });
        var freeDelete = await freeService.DeleteAsync(freeFacilitator, freeSeeded.Columns[0].Id);
        var guestCreate = await proService.CreateAsync(
            guestCaller,
            proSeeded.Retrospective.Id,
            new CreateColumnRequest { Title = "Custom" });
        var guestRename = await proService.RenameAsync(
            guestCaller,
            proSeeded.Columns[0].Id,
            new UpdateColumnRequest { Title = "Renamed" });
        var guestDelete = await proService.DeleteAsync(guestCaller, proSeeded.Columns[0].Id);

        // Assert
        Assert.That(freeCreate.IsSuccess, Is.False);
        Assert.That(freeCreate.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(freeCreate.Message, Does.Contain("Pro plan"));
        Assert.That(freeRename.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(freeDelete.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(guestCreate.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(guestRename.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(guestDelete.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task Create_ValidatesTitleUniquenessAndColumnLimit()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var blank = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = " " });
        var tooLong = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = new string('a', 61) });
        var duplicate = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = "  what WENT well " });
        for (var index = 0; index < 7; index++)
        {
            var added = await service.CreateAsync(
                facilitator,
                seeded.Retrospective.Id,
                new CreateColumnRequest { Title = $"Extra {index}" });
            Assert.That(added.IsSuccess, Is.True);
        }

        var overLimit = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = "One too many" });

        // Assert
        Assert.That(blank.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(tooLong.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(overLimit.IsSuccess, Is.False);
        Assert.That(overLimit.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(overLimit.Message, Does.Contain("10 tabs"));
        Assert.That(
            await database.Context.RetrospectiveColumns.CountAsync(c => c.RetrospectiveId == seeded.Retrospective.Id),
            Is.EqualTo(10));
    }

    [Test]
    public async Task Delete_NonEmptyColumnReturnsConflictAndRemainingPositionsAreCompacted()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Keep me", seeded.Columns[1].Id);

        // Act
        var blocked = await service.DeleteAsync(facilitator, seeded.Columns[1].Id);
        var deleted = await service.DeleteAsync(facilitator, seeded.Columns[0].Id);
        var remaining = await database.Context.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == seeded.Retrospective.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();

        // Assert
        Assert.That(blocked.IsSuccess, Is.False);
        Assert.That(blocked.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(blocked.Message, Does.Contain("1 card"));
        Assert.That(await database.Context.RetrospectiveColumns.AnyAsync(c => c.Id == seeded.Columns[1].Id), Is.True);
        Assert.That(deleted.IsSuccess, Is.True);
        Assert.That(remaining.Select(c => c.Id), Is.EqualTo(new[] { seeded.Columns[1].Id, seeded.Columns[2].Id }));
        Assert.That(remaining.Select(c => c.Position), Is.EqualTo(new[] { 0, 1 }));
        Assert.That(notifier.Events.Any(e => e.EventType == "ColumnDeleted"), Is.True);
    }

    [Test]
    public async Task Reorder_AllowsParticipantsAndValidatesExactColumnSet()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, guest);
        var reorderedIds = new[] { seeded.Columns[2].Id, seeded.Columns[0].Id, seeded.Columns[1].Id };

        // Act
        var success = await service.ReorderAsync(
            caller,
            seeded.Retrospective.Id,
            new ReorderColumnsRequest { ColumnIds = reorderedIds });
        var stored = await database.Context.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == seeded.Retrospective.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();
        var missing = await service.ReorderAsync(
            caller,
            seeded.Retrospective.Id,
            new ReorderColumnsRequest { ColumnIds = [seeded.Columns[0].Id, seeded.Columns[1].Id] });
        var duplicate = await service.ReorderAsync(
            caller,
            seeded.Retrospective.Id,
            new ReorderColumnsRequest
            {
                ColumnIds = [seeded.Columns[0].Id, seeded.Columns[0].Id, seeded.Columns[1].Id]
            });
        var foreign = await service.ReorderAsync(
            caller,
            seeded.Retrospective.Id,
            new ReorderColumnsRequest
            {
                ColumnIds = [seeded.Columns[0].Id, seeded.Columns[1].Id, Guid.NewGuid()]
            });

        // Assert
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Select(c => c.Id), Is.EqualTo(reorderedIds));
        Assert.That(success.Data!.Select(c => c.Position), Is.EqualTo(new[] { 0, 1, 2 }));
        Assert.That(stored.Select(c => c.Id), Is.EqualTo(reorderedIds));
        Assert.That(stored.Select(c => c.Position), Is.EqualTo(new[] { 0, 1, 2 }));
        Assert.That(notifier.Events.Any(e => e.EventType == "ColumnsReordered"), Is.True);
        Assert.That(missing.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(foreign.Error, Is.EqualTo(ResultError.Invalid));
    }

    [Test]
    public async Task Reorder_IsAllowedOnFreePlanForExistingColumns()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Free);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var service = CreateService(database, new RecordingNotifier());
        var reorderedIds = new[] { seeded.Columns[1].Id, seeded.Columns[0].Id, seeded.Columns[2].Id };

        // Act
        var result = await service.ReorderAsync(
            TestData.AsParticipant(seeded, guest),
            seeded.Retrospective.Id,
            new ReorderColumnsRequest { ColumnIds = reorderedIds });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Select(c => c.Id), Is.EqualTo(reorderedIds));
    }

    [Test]
    public async Task CompletedRetrospective_IsReadOnlyForColumnMutations()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Pro);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var create = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateColumnRequest { Title = "Late" });
        var rename = await service.RenameAsync(
            facilitator,
            seeded.Columns[0].Id,
            new UpdateColumnRequest { Title = "Late" });
        var delete = await service.DeleteAsync(facilitator, seeded.Columns[0].Id);
        var reorder = await service.ReorderAsync(
            facilitator,
            seeded.Retrospective.Id,
            new ReorderColumnsRequest { ColumnIds = seeded.Columns.Select(c => c.Id).Reverse().ToList() });

        // Assert
        Assert.That(create.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(rename.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(delete.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(reorder.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Operations_ReturnNotFoundForUnknownRetrospectiveOrColumn()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var rename = await service.RenameAsync(
            facilitator,
            Guid.NewGuid(),
            new UpdateColumnRequest { Title = "Missing" });
        var delete = await service.DeleteAsync(facilitator, Guid.NewGuid());
        var create = await service.CreateAsync(
            facilitator,
            Guid.NewGuid(),
            new CreateColumnRequest { Title = "Missing" });
        var reorder = await service.ReorderAsync(
            facilitator,
            Guid.NewGuid(),
            new ReorderColumnsRequest { ColumnIds = [] });

        // Assert
        Assert.That(rename.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(delete.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(create.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(reorder.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task Delete_MovesPrivateDraftsAndProtectsTheLastColumn()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, WorkspacePlan.Pro);
        var draft = await TestData.AddDraftAsync(
            database,
            seeded,
            seeded.FacilitatorParticipant,
            "Private draft",
            seeded.Columns[0].Id);
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var deletedFirst = await service.DeleteAsync(facilitator, seeded.Columns[0].Id);
        var movedDraft = await database.Context.FeedbackDrafts
            .AsNoTracking()
            .SingleAsync(d => d.Id == draft.Id);
        var deletedThird = await service.DeleteAsync(facilitator, seeded.Columns[2].Id);
        var blockedLast = await service.DeleteAsync(facilitator, seeded.Columns[1].Id);

        // Assert
        Assert.That(deletedFirst.IsSuccess, Is.True);
        Assert.That(movedDraft.ColumnId, Is.EqualTo(seeded.Columns[1].Id));
        Assert.That(deletedThird.IsSuccess, Is.True);
        Assert.That(blockedLast.IsSuccess, Is.False);
        Assert.That(blockedLast.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(blockedLast.Message, Does.Contain("at least one tab"));
        Assert.That(
            await database.Context.RetrospectiveColumns.CountAsync(c => c.RetrospectiveId == seeded.Retrospective.Id),
            Is.EqualTo(1));
        Assert.That(
            await database.Context.FeedbackDrafts.AsNoTracking().SingleAsync(d => d.Id == draft.Id),
            Is.Not.Null);
    }

    private static RetrospectiveColumnService CreateService(TestDatabase database, RecordingNotifier notifier)
        => new(
            database.Context,
            new RetrospectiveAccessPolicy(database.Context),
            new PlanService(database.Context),
            notifier);
}
