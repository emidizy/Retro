using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Services;
using Retro.Application.Summaries.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Summaries.Services;

public class ExportServiceTests
{
    [Test]
    public async Task MarkdownExport_ContainsStructuredSections()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Great demo", FeedbackCategory.WentWell);
        var access = new RetrospectiveAccessPolicy(database.Context);
        var summaryService = new SummaryService(database.Context, access, NoopRetroMetrics.Instance);
        var exportService = new ExportService(database.Context, access, summaryService, new PlanService(database.Context), NoopRetroMetrics.Instance);

        // Act
        var result = await exportService.ExportMarkdownAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Does.Contain("# Retrospective Summary: Sprint Test"));
        Assert.That(result.Data, Does.Contain("## What Went Well"));
        Assert.That(result.Data, Does.Contain("Great demo"));
        Assert.That(result.Data, Does.Contain("## Statistics"));
    }

    [Test]
    public async Task CsvExport_IsForbiddenOnFreePlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Free);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Comma, \"quote\" and newline\nhere", FeedbackCategory.WentWell);
        var access = new RetrospectiveAccessPolicy(database.Context);
        var summaryService = new SummaryService(database.Context, access, NoopRetroMetrics.Instance);
        var exportService = new ExportService(database.Context, access, summaryService, new PlanService(database.Context), NoopRetroMetrics.Instance);

        // Act
        var result = await exportService.ExportCsvAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task CsvExport_EscapesValuesOnProPlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Completed, WorkspacePlan.Pro);
        await TestData.AddFeedbackAsync(database, seeded, seeded.FacilitatorParticipant, "Comma, \"quote\" and newline\nhere", FeedbackCategory.WentWell);
        var access = new RetrospectiveAccessPolicy(database.Context);
        var summaryService = new SummaryService(database.Context, access, NoopRetroMetrics.Instance);
        var exportService = new ExportService(database.Context, access, summaryService, new PlanService(database.Context), NoopRetroMetrics.Instance);

        // Act
        var result = await exportService.ExportCsvAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Does.Contain("RecordType,Id,Content"));
        Assert.That(result.Data, Does.Contain("\"Comma, \"\"quote\"\" and newline\nhere\""));
    }
}
