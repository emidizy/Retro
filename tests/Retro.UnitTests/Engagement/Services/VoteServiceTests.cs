using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Engagement.Services;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Engagement.Services;

public class VoteServiceTests
{
    [Test]
    public async Task Votes_EnforceLimitPerParticipant()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing, votesPerParticipant: 2);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var notifier = new RecordingNotifier();
        var service = new VoteService(database.Context, new RetrospectiveAccessPolicy(database.Context), notifier, NoopRetroMetrics.Instance);
        var first = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "One", FeedbackCategory.WentWell);
        var second = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Two", FeedbackCategory.WentWell);
        var third = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Three", FeedbackCategory.WentWell);

        // Act
        var v1 = await service.AddAsync(caller, first.Id);
        var v2 = await service.AddAsync(caller, second.Id);
        var v3 = await service.AddAsync(caller, third.Id);

        // Assert
        Assert.That(v1.IsSuccess, Is.True);
        Assert.That(v2.IsSuccess, Is.True);
        Assert.That(v3.IsSuccess, Is.False);
        Assert.That(v3.Error, Is.EqualTo(ResultError.Conflict));
    }

    [Test]
    public async Task Votes_RejectDuplicateAndAllowRemoval()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var service = new VoteService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "One", FeedbackCategory.WentWell);

        // Act
        var added = await service.AddAsync(caller, item.Id);
        var duplicate = await service.AddAsync(caller, item.Id);
        var removed = await service.RemoveAsync(caller, item.Id);

        // Assert
        Assert.That(added.IsSuccess, Is.True);
        Assert.That(added.Data, Is.EqualTo(1));
        Assert.That(duplicate.IsSuccess, Is.False);
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(removed.IsSuccess, Is.True);
        Assert.That(removed.Data, Is.EqualTo(0));
    }

    [Test]
    public async Task Votes_OnlyAvailableDuringDiscussion()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        var caller = TestData.AsParticipant(seeded, seeded.FacilitatorParticipant);
        var service = new VoteService(database.Context, new RetrospectiveAccessPolicy(database.Context), new RecordingNotifier(), NoopRetroMetrics.Instance);
        var item = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "One", FeedbackCategory.WentWell);

        // Act
        var result = await service.AddAsync(caller, item.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }
}
