using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Retro.Application.ActionItems.Dtos;
using Retro.Application.ActionItems.Services;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.ActionItems.Enums;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.ActionItems.Services;

public class ActionItemServiceTests
{
    [Test]
    public async Task GetActions_ReturnsActionsForAccessibleRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var feedback = await TestData.AddFeedbackAsync(database, seeded, guest, "Note", FeedbackCategory.Improvement);
        await TestData.AddActionItemAsync(database, seeded, "Follow up", feedback.Id, guest.Id, new DateOnly(2027, 1, 15));
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database, new RecordingNotifier());

        // Act
        var success = await service.GetActionsAsync(TestData.AsParticipant(seeded, seeded.FacilitatorParticipant), seeded.Retrospective.Id);
        var denied = await service.GetActionsAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data, Has.Count.EqualTo(1));
        Assert.That(success.Data![0].AssignedToDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task Create_ValidatesFacilitatorDescriptionAndReferences()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var feedback = await TestData.AddFeedbackAsync(database, seeded, guest, "Note", FeedbackCategory.Improvement);
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var nonFacilitator = TestData.AsParticipant(seeded, guest);

        // Act
        var denied = await service.CreateAsync(nonFacilitator, seeded.Retrospective.Id, new CreateActionItemRequest { Description = "Action" });
        var invalid = await service.CreateAsync(facilitator, seeded.Retrospective.Id, new CreateActionItemRequest { Description = " " });
        var missingFeedback = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateActionItemRequest { Description = "Action", FeedbackItemId = Guid.NewGuid() });
        var missingParticipant = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateActionItemRequest { Description = "Action", AssignedToParticipantId = Guid.NewGuid() });
        var success = await service.CreateAsync(
            facilitator,
            seeded.Retrospective.Id,
            new CreateActionItemRequest
            {
                Description = "Follow up",
                FeedbackItemId = feedback.Id,
                AssignedToParticipantId = guest.Id,
                DueDate = new DateOnly(2027, 1, 15)
            });

        // Assert
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(invalid.IsSuccess, Is.False);
        Assert.That(missingFeedback.IsSuccess, Is.False);
        Assert.That(missingFeedback.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(missingParticipant.IsSuccess, Is.False);
        Assert.That(missingParticipant.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.AssignedToDisplayName, Is.EqualTo("Guest"));
        Assert.That(await database.Context.ActionItems.AnyAsync(a => a.Id == success.Data.Id), Is.True);
        Assert.That(notifier.Events.Single(e => e.EventType == "ActionItemCreated").Payload, Is.EqualTo(success.Data));
    }

    [Test]
    public async Task Update_ValidatesExistingItemFacilitatorStatusAndReferences()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var action = await TestData.AddActionItemAsync(database, seeded, "Follow up");
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var nonFacilitator = TestData.AsParticipant(seeded, guest);

        // Act
        var missing = await service.UpdateAsync(facilitator, Guid.NewGuid(), ValidUpdateRequest());
        var denied = await service.UpdateAsync(nonFacilitator, action.Id, ValidUpdateRequest());
        var invalidDescription = await service.UpdateAsync(
            facilitator,
            action.Id,
            new UpdateActionItemRequest { Description = " ", Status = ActionItemStatus.InProgress });
        var invalidStatus = await service.UpdateAsync(
            facilitator,
            action.Id,
            new UpdateActionItemRequest { Description = "Follow up", Status = (ActionItemStatus)999 });
        var missingParticipant = await service.UpdateAsync(
            facilitator,
            action.Id,
            new UpdateActionItemRequest { Description = "Follow up", Status = ActionItemStatus.InProgress, AssignedToParticipantId = Guid.NewGuid() });
        var success = await service.UpdateAsync(
            facilitator,
            action.Id,
            new UpdateActionItemRequest
            {
                Description = "Updated",
                Status = ActionItemStatus.Completed,
                AssignedToParticipantId = guest.Id,
                DueDate = new DateOnly(2027, 2, 1)
            });

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(invalidDescription.IsSuccess, Is.False);
        Assert.That(invalidStatus.IsSuccess, Is.False);
        Assert.That(missingParticipant.IsSuccess, Is.False);
        Assert.That(missingParticipant.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Description, Is.EqualTo("Updated"));
        Assert.That(success.Data.Status, Is.EqualTo(ActionItemStatus.Completed));
        Assert.That(success.Data.AssignedToDisplayName, Is.EqualTo("Guest"));
        Assert.That(notifier.Events.Any(e => e.EventType == "ActionItemUpdated"), Is.True);
    }

    [Test]
    public async Task Delete_ValidatesAndRemovesActionItem()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var action = await TestData.AddActionItemAsync(database, seeded, "Follow up");
        var notifier = new RecordingNotifier();
        var service = CreateService(database, notifier);
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var missing = await service.DeleteAsync(facilitator, Guid.NewGuid());
        var denied = await service.DeleteAsync(TestData.AsParticipant(seeded, guest), action.Id);
        var success = await service.DeleteAsync(facilitator, action.Id);

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(await database.Context.ActionItems.AnyAsync(a => a.Id == action.Id), Is.False);
        Assert.That(notifier.Events.Any(e => e.EventType == "ActionItemDeleted"), Is.True);
    }

    [Test]
    public async Task CreateUpdateAndDelete_RequireDiscussionStage()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var action = await TestData.AddActionItemAsync(database, seeded, "Follow up");
        var service = CreateService(database, new RecordingNotifier());
        var facilitator = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);

        // Act
        var create = await service.CreateAsync(facilitator, seeded.Retrospective.Id, new CreateActionItemRequest { Description = "New" });
        var update = await service.UpdateAsync(facilitator, action.Id, ValidUpdateRequest());
        var delete = await service.DeleteAsync(facilitator, action.Id);

        // Assert
        Assert.That(create.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(update.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(delete.Error, Is.EqualTo(ResultError.Conflict));
    }

    private static UpdateActionItemRequest ValidUpdateRequest() => new()
    {
        Description = "Follow up",
        Status = ActionItemStatus.InProgress
    };

    private static ActionItemService CreateService(TestDatabase database, RecordingNotifier notifier)
        => new(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);
}
