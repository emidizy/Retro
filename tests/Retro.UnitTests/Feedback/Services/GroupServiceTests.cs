using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Feedback.Services;

public class GroupServiceTests
{
    [Test]
    public async Task Create_RequiresParticipantAndDiscussionStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var nonParticipant = await service.CreateAsync(
            new CallerContext(outsider.Id, null, null),
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { ColumnId = seeded.Columns[0].Id, Title = "Process" });
        var wrongStage = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { ColumnId = seeded.Columns[0].Id, Title = "Process" });

        // Assert
        Assert.That(nonParticipant.IsSuccess, Is.False);
        Assert.That(nonParticipant.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(wrongStage.IsSuccess, Is.False);
        Assert.That(wrongStage.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Create_ValidatesTitleAndBroadcasts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var invalid = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { ColumnId = seeded.Columns[0].Id, Title = " " });
        var success = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { ColumnId = seeded.Columns[1].Id, Title = "Process" });

        // Assert
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("Process"));
        Assert.That(success.Data.ColumnId, Is.EqualTo(seeded.Columns[1].Id));
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == success.Data.Id), Is.True);
        Assert.That(notifier.Events.Single(e => e.EventType == "FeedbackGroupCreated").Payload, Is.EqualTo(success.Data));
    }

    [Test]
    public async Task Create_RequiresTabFromTheSameRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var other = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var service = CreateService(database, new RecordingNotifier());
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var missingColumn = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { Title = "Process" });
        var wrongColumn = await service.CreateAsync(
            caller,
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { ColumnId = other.Columns[0].Id, Title = "Process" });

        // Assert
        Assert.That(missingColumn.IsSuccess, Is.False);
        Assert.That(missingColumn.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(wrongColumn.IsSuccess, Is.False);
        Assert.That(wrongColumn.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task Update_ValidatesExistingGroupAndUpdatesTitle()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var group = await TestData.AddGroupAsync(database, seeded, "Original");

        // Act
        var missing = await service.UpdateAsync(caller, Guid.NewGuid(), new UpdateFeedbackGroupRequest { Title = "Updated" });
        var invalid = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = new string('x', 201) });
        var success = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = "Updated" });
        var cleared = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = " " });

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("Updated"));
        Assert.That(cleared.IsSuccess, Is.True);
        Assert.That(cleared.Data!.Title, Is.Null);
        Assert.That((await database.Context.FeedbackGroups.FindAsync(group.Id))!.Title, Is.Null);
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupUpdated"), Is.True);
    }

    [Test]
    public async Task Delete_RemovesGroupUnassignsFeedbackAndBroadcasts()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var group = await TestData.AddGroupAsync(database, seeded, "Process", columnId: seeded.Columns[0].Id);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Note", seeded.Columns[0].Id);
        item.AssignGroup(group.Id);
        await database.Context.SaveChangesAsync();

        // Act
        var missing = await service.DeleteAsync(caller, Guid.NewGuid());
        var success = await service.DeleteAsync(caller, group.Id);

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == group.Id), Is.False);
        Assert.That((await database.Context.FeedbackItems.FindAsync(item.Id))!.GroupId, Is.Null);
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupDeleted"), Is.True);
    }

    [Test]
    public async Task AddFeedback_ValidatesGroupFeedbackAndDiscussionStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var group = await TestData.AddGroupAsync(database, seeded, "Process");
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Note", seeded.Columns[2].Id);

        // Act
        var missingGroup = await service.AddFeedbackAsync(caller, Guid.NewGuid(), new AddFeedbackToGroupRequest { FeedbackItemId = item.Id });
        var missingItem = await service.AddFeedbackAsync(caller, group.Id, new AddFeedbackToGroupRequest { FeedbackItemId = Guid.NewGuid() });
        var success = await service.AddFeedbackAsync(caller, group.Id, new AddFeedbackToGroupRequest { FeedbackItemId = item.Id });

        // Assert
        Assert.That(missingGroup.IsSuccess, Is.False);
        Assert.That(missingGroup.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(missingItem.IsSuccess, Is.False);
        Assert.That(missingItem.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.GroupId, Is.EqualTo(group.Id));
        Assert.That(success.Data.ColumnId, Is.EqualTo(group.ColumnId));
        Assert.That((await database.Context.FeedbackItems.FindAsync(item.Id))!.GroupId, Is.EqualTo(group.Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(item.Id))!.ColumnId, Is.EqualTo(group.ColumnId));
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackMoved"), Is.True);
    }

    [Test]
    public async Task GroupWith_CreatesGroupAndMovesBothCardsIntoTargetTab()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var source = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Source", seeded.Columns[1].Id);
        var target = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Target", seeded.Columns[0].Id);

        // Act
        var result = await service.GroupWithAsync(
            caller,
            source.Id,
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Group.ColumnId, Is.EqualTo(seeded.Columns[0].Id));
        Assert.That(result.Data.Group.Title, Is.Null);
        Assert.That(result.Data.Group.FeedbackCount, Is.EqualTo(2));
        Assert.That(result.Data.MovedFeedbackIds, Is.EquivalentTo(new[] { source.Id, target.Id }));
        Assert.That((await database.Context.FeedbackItems.FindAsync(source.Id))!.GroupId, Is.EqualTo(result.Data.Group.Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(source.Id))!.ColumnId, Is.EqualTo(seeded.Columns[0].Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(target.Id))!.GroupId, Is.EqualTo(result.Data.Group.Id));
        Assert.That(notifier.Events.Count(e => e.EventType == "FeedbackGroupCreated"), Is.EqualTo(1));
        Assert.That(notifier.Events.Count(e => e.EventType == "FeedbackMoved"), Is.EqualTo(2));
    }

    [Test]
    public async Task GroupWith_AddsCardToExistingTargetGroup()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var group = await TestData.AddGroupAsync(database, seeded, "Existing", columnId: seeded.Columns[0].Id);
        var target = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Target", seeded.Columns[0].Id);
        target.AssignGroup(group.Id);
        var source = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Source", seeded.Columns[1].Id);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await service.GroupWithAsync(
            caller,
            source.Id,
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Group.Id, Is.EqualTo(group.Id));
        Assert.That(result.Data.Group.FeedbackCount, Is.EqualTo(2));
        Assert.That(result.Data.MovedFeedbackIds, Is.EqualTo(new[] { source.Id }));
        Assert.That((await database.Context.FeedbackItems.FindAsync(source.Id))!.GroupId, Is.EqualTo(group.Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(source.Id))!.ColumnId, Is.EqualTo(seeded.Columns[0].Id));
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupCreated"), Is.False);
        Assert.That(notifier.Events.Count(e => e.EventType == "FeedbackMoved"), Is.EqualTo(1));
    }

    [Test]
    public async Task GroupWith_TakingCardFromPairDissolvesSourceStack()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var sourceGroup = await TestData.AddGroupAsync(database, seeded, "Source stack", columnId: seeded.Columns[0].Id);
        var targetGroup = await TestData.AddGroupAsync(database, seeded, "Target stack", columnId: seeded.Columns[0].Id);
        var source = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Source", seeded.Columns[0].Id);
        var leftover = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Leftover", seeded.Columns[0].Id);
        var target = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Target", seeded.Columns[0].Id);
        source.AssignGroup(sourceGroup.Id);
        leftover.AssignGroup(sourceGroup.Id);
        target.AssignGroup(targetGroup.Id);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await service.GroupWithAsync(
            caller,
            source.Id,
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Id });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Group.Id, Is.EqualTo(targetGroup.Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(source.Id))!.GroupId, Is.EqualTo(targetGroup.Id));
        Assert.That((await database.Context.FeedbackItems.FindAsync(leftover.Id))!.GroupId, Is.Null);
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == sourceGroup.Id), Is.False);
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackGroupDeleted"), Is.True);
        Assert.That(notifier.Events.Count(e => e.EventType == "FeedbackMoved"), Is.EqualTo(2));
    }

    [Test]
    public async Task GroupWith_ValidatesCardsStageAndParticipant()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var collecting = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var outsider = await TestData.AddUserAsync(database, "group-outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var source = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Source", seeded.Columns[0].Id);
        var target = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Target", seeded.Columns[0].Id);
        var collectingItem = await TestData.AddFeedbackAsync(database, collecting, collecting.FacilitatorParticipant, "Early", collecting.Columns[0].Id);
        var collectingTarget = await TestData.AddFeedbackAsync(database, collecting, collecting.FacilitatorParticipant, "Early 2", collecting.Columns[0].Id);

        // Act
        var self = await service.GroupWithAsync(caller, source.Id, new GroupWithFeedbackRequest { TargetFeedbackId = source.Id });
        var missing = await service.GroupWithAsync(caller, source.Id, new GroupWithFeedbackRequest { TargetFeedbackId = Guid.NewGuid() });
        var forbidden = await service.GroupWithAsync(
            new CallerContext(outsider.Id, null, null),
            source.Id,
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Id });
        var wrongStage = await service.GroupWithAsync(
            TestData.AsParticipant(collecting, collecting.FacilitatorParticipant),
            collectingItem.Id,
            new GroupWithFeedbackRequest { TargetFeedbackId = collectingTarget.Id });

        // Assert
        Assert.That(self.IsSuccess, Is.False);
        Assert.That(self.Error, Is.EqualTo(ResultError.Invalid));
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(forbidden.IsSuccess, Is.False);
        Assert.That(forbidden.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(wrongStage.IsSuccess, Is.False);
        Assert.That(wrongStage.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task UpdateAndDelete_RequireDiscussionStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var service = CreateService(database, new RecordingNotifier());
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var group = await TestData.AddGroupAsync(database, seeded, "Process");

        // Act
        var update = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = "Updated" });
        var delete = await service.DeleteAsync(caller, group.Id);

        // Assert
        Assert.That(update.IsSuccess, Is.False);
        Assert.That(update.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(delete.IsSuccess, Is.False);
        Assert.That(delete.Error, Is.EqualTo(ResultError.Conflict));
    }

    private static GroupService CreateService(TestDatabase database, RecordingNotifier notifier)
        => new(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);
}
