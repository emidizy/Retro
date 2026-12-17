using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Engagement.Dtos;
using Retro.Application.Engagement.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Engagement.Enums;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Engagement.Services;

public class ReactionServiceTests
{
    [Test]
    public async Task Reactions_ToggleAndEnforceUniqueness()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var notifier = new RecordingNotifier();
        var service = new ReactionService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "One", FeedbackCategory.WentWell);

        // Act
        var added = await service.AddAsync(caller, item.Id, new AddReactionRequest { ReactionType = ReactionType.Heart });
        var duplicate = await service.AddAsync(caller, item.Id, new AddReactionRequest { ReactionType = ReactionType.Heart });
        var removed = await service.RemoveAsync(caller, item.Id, ReactionType.Heart);

        // Assert
        Assert.That(added.IsSuccess, Is.True);
        Assert.That(added.Data!.Count, Is.EqualTo(1));
        Assert.That(added.Data.ReactedByMe, Is.True);
        Assert.That(duplicate.IsSuccess, Is.False);
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(removed.IsSuccess, Is.True);
        Assert.That(removed.Data!.Count, Is.EqualTo(0));
        Assert.That(notifier.Events.Select(e => e.EventType), Is.EquivalentTo(new[]
        {
            "ReactionAdded",
            "ReactionRemoved"
        }));
    }

    [Test]
    public async Task Reactions_OnlyAvailableDuringDiscussion()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var service = new ReactionService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "One", FeedbackCategory.WentWell);

        // Act
        var result = await service.AddAsync(caller, item.Id, new AddReactionRequest { ReactionType = ReactionType.Heart });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }
}
