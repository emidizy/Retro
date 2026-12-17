using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Feedback.Enums;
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
            new CreateFeedbackGroupRequest { Title = "Process" });
        var wrongStage = await service.CreateAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id,
            new CreateFeedbackGroupRequest { Title = "Process" });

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
        var invalid = await service.CreateAsync(caller, seeded.Retrospective.Id, new CreateFeedbackGroupRequest { Title = " " });
        var success = await service.CreateAsync(caller, seeded.Retrospective.Id, new CreateFeedbackGroupRequest { Title = "Process" });

        // Assert
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("Process"));
        Assert.That(await database.Context.FeedbackGroups.AnyAsync(g => g.Id == success.Data.Id), Is.True);
        Assert.That(notifier.Events.Single(e => e.EventType == "FeedbackGroupCreated").Payload, Is.EqualTo(success.Data));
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
        var invalid = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = "" });
        var success = await service.UpdateAsync(caller, group.Id, new UpdateFeedbackGroupRequest { Title = "Updated" });

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Title, Is.EqualTo("Updated"));
        Assert.That((await database.Context.FeedbackGroups.FindAsync(group.Id))!.Title, Is.EqualTo("Updated"));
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
        var group = await TestData.AddGroupAsync(database, seeded, "Process");
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Note", FeedbackCategory.Improvement);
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
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Note", FeedbackCategory.Improvement);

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
        Assert.That((await database.Context.FeedbackItems.FindAsync(item.Id))!.GroupId, Is.EqualTo(group.Id));
        Assert.That(notifier.Events.Any(e => e.EventType == "FeedbackMoved"), Is.True);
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
