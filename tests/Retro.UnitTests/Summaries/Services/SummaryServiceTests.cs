using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Services;
using Retro.Application.Summaries.Services;
using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Engagement.Enums;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Summaries.Services;

public class SummaryServiceTests
{
    [Test]
    public async Task Summary_AggregatesCompletedRetrospective()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Pro);
        var db = database.Context;
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var named = await TestData.AddParticipantAsync(database, seeded, "Alice", isAnonymous: false);

        var wentWell = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Great pairing", seeded.Columns[0].Id);
        var challenge = await TestData.AddFeedbackAsync(database, seeded, named, "Flaky CI", seeded.Columns[1].Id);
        await TestData.AddFeedbackAsync(database, seeded, guest, "Anonymous idea", seeded.Columns[2].Id, isAnonymous: true);

        var group = new FeedbackGroup(seeded.Retrospective.Id, seeded.Columns[0].Id, "Tooling", seeded.FacilitatorParticipant.Id);
        await db.FeedbackGroups.AddAsync(group);
        await db.SaveChangesAsync();
        wentWell.AssignGroup(group.Id);
        await db.Votes.AddAsync(new Vote(wentWell.Id, named.Id));
        await db.Votes.AddAsync(new Vote(challenge.Id, seeded.FacilitatorParticipant.Id));
        await db.Votes.AddAsync(new Vote(wentWell.Id, seeded.FacilitatorParticipant.Id));
        await db.Reactions.AddAsync(new Reaction(wentWell.Id, named.Id, ReactionType.ThumbsUp));
        await db.Reactions.AddAsync(new Reaction(wentWell.Id, guest.Id, ReactionType.Heart));
        await db.ActionItems.AddAsync(new ActionItem(seeded.Retrospective.Id, "Stabilise CI", challenge.Id, named.Id, new DateOnly(2027, 1, 15)));
        await db.SaveChangesAsync();

        var service = new SummaryService(db, new RetrospectiveAccessPolicy(db), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GenerateAsync(new CallerContext(seeded.Facilitator.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var summary = result.Data!;
        Assert.That(summary.TemplateType, Is.EqualTo(RetrospectiveTemplate.Classic));
        Assert.That(summary.Categories, Has.Count.EqualTo(3));
        var wentWellItems = summary.Categories.Single(c => c.ColumnId == seeded.Columns[0].Id).Items;
        var challengeItems = summary.Categories.Single(c => c.ColumnId == seeded.Columns[1].Id).Items;
        var improvementItems = summary.Categories.Single(c => c.ColumnId == seeded.Columns[2].Id).Items;
        Assert.That(wentWellItems, Has.Count.EqualTo(1));
        Assert.That(wentWellItems[0].VoteCount, Is.EqualTo(2));
        Assert.That(wentWellItems[0].ReactionCount, Is.EqualTo(2));
        Assert.That(wentWellItems[0].GroupTitle, Is.EqualTo("Tooling"));
        Assert.That(challengeItems[0].AuthorDisplayName, Is.EqualTo("Alice"));
        Assert.That(improvementItems[0].AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(summary.DiscussionHighlights.MostVoted[0].Content, Is.EqualTo("Great pairing"));
        Assert.That(summary.DiscussionHighlights.MostReacted[0].Content, Is.EqualTo("Great pairing"));
        Assert.That(summary.DiscussionHighlights.Groups, Has.Count.EqualTo(1));
        Assert.That(summary.DiscussionHighlights.Groups[0].Items[0].Content, Is.EqualTo("Great pairing"));
        Assert.That(summary.ActionItems, Has.Count.EqualTo(1));
        Assert.That(summary.ActionItems[0].AssignedToDisplayName, Is.EqualTo("Alice"));
        Assert.That(summary.Statistics.TotalFeedbackItems, Is.EqualTo(3));
        Assert.That(summary.Statistics.TotalVotes, Is.EqualTo(3));
        Assert.That(summary.Statistics.TotalReactions, Is.EqualTo(2));
        Assert.That(summary.Statistics.GroupCount, Is.EqualTo(1));
        Assert.That(summary.Statistics.ActionItemCount, Is.EqualTo(1));
        Assert.That(summary.Statistics.ParticipantCount, Is.EqualTo(3));
    }

    [Test]
    public async Task Summary_UsesTemplateColumns()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            RetrospectiveStatus.Completed,
            WorkspacePlan.Pro,
            template: RetrospectiveTemplate.StartStopContinue);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Start pairing", seeded.Columns[0].Id);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Stop late scope", seeded.Columns[1].Id);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Continue demos", seeded.Columns[2].Id);
        var service = new SummaryService(database.Context, new RetrospectiveAccessPolicy(database.Context), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GenerateAsync(new CallerContext(seeded.Facilitator.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var summary = result.Data!;
        Assert.That(summary.TemplateType, Is.EqualTo(RetrospectiveTemplate.StartStopContinue));
        Assert.That(summary.Categories.Select(c => c.Title), Is.EqualTo(new[]
        {
            "Start",
            "Stop",
            "Continue"
        }));
        Assert.That(summary.Categories.Select(c => c.ColumnId), Is.EqualTo(seeded.Columns.Select(c => c.Id)));
        Assert.That(summary.Categories.Single(c => c.ColumnId == seeded.Columns[0].Id).Items, Has.Count.EqualTo(1));
        Assert.That(summary.Categories.Single(c => c.ColumnId == seeded.Columns[2].Id).Items[0].Content, Is.EqualTo("Continue demos"));
    }

    [Test]
    public async Task Summary_UsesRenamedAndCustomColumnTitles()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Pro);
        var db = database.Context;
        var highlights = seeded.Columns[0];
        highlights.Rename("Highlights");
        var custom = new RetrospectiveColumn(seeded.Retrospective.Id, "Shout-outs", 3);
        await db.RetrospectiveColumns.AddAsync(custom);
        await db.SaveChangesAsync();
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Great pairing", highlights.Id);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Thank you", custom.Id);
        var service = new SummaryService(db, new RetrospectiveAccessPolicy(db), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GenerateAsync(new CallerContext(seeded.Facilitator.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var summary = result.Data!;
        Assert.That(summary.Categories.Select(c => c.Title), Is.EqualTo(new[]
        {
            "Highlights",
            "What didn't go well",
            "Ideas for improvement",
            "Shout-outs"
        }));
        Assert.That(summary.Categories.Single(c => c.ColumnId == custom.Id).Items[0].Content, Is.EqualTo("Thank you"));
    }

    [Test]
    public async Task Summary_ExcludesPrivateFeedback()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Pro);
        var db = database.Context;
        var publicItem = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Public note", seeded.Columns[0].Id);
        var privateItem = await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Private note", seeded.Columns[1].Id);
        privateItem.SetPrivate(true);
        await db.Votes.AddAsync(new Vote(publicItem.Id, seeded.FacilitatorParticipant.Id));
        await db.Votes.AddAsync(new Vote(privateItem.Id, seeded.FacilitatorParticipant.Id));
        await db.Reactions.AddAsync(new Reaction(publicItem.Id, seeded.FacilitatorParticipant.Id, ReactionType.ThumbsUp));
        await db.Reactions.AddAsync(new Reaction(privateItem.Id, seeded.FacilitatorParticipant.Id, ReactionType.Heart));
        await db.SaveChangesAsync();
        var service = new SummaryService(db, new RetrospectiveAccessPolicy(db), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GenerateAsync(new CallerContext(seeded.Facilitator.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var summary = result.Data!;
        Assert.That(summary.Categories.SelectMany(c => c.Items).Select(i => i.Content), Is.EqualTo(new[] { "Public note" }));
        Assert.That(summary.DiscussionHighlights.MostVoted.Select(i => i.Content), Is.EqualTo(new[] { "Public note" }));
        Assert.That(summary.DiscussionHighlights.MostReacted.Select(i => i.Content), Is.EqualTo(new[] { "Public note" }));
        Assert.That(summary.Statistics.TotalFeedbackItems, Is.EqualTo(1));
        Assert.That(summary.Statistics.TotalVotes, Is.EqualTo(1));
        Assert.That(summary.Statistics.TotalReactions, Is.EqualTo(1));
    }

    [Test]
    public async Task Summary_RequiresCompletedSession()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Discussing);
        var service = new SummaryService(database.Context, new RetrospectiveAccessPolicy(database.Context), NoopRetroMetrics.Instance);

        // Act
        var result = await service.GenerateAsync(new CallerContext(seeded.Facilitator.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Conflict));
    }
}
