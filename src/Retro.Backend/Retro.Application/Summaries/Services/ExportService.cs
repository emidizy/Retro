using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Interfaces;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Feedback.Enums;

namespace Retro.Application.Summaries.Services;

public sealed class ExportService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    ISummaryService summaryService,
    IPlanService planService,
    IRetroMetrics metrics) : IExportService
{
    public async Task<Result<string>> ExportMarkdownAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var permitted = await EnsureExportPermittedAsync(caller, retrospectiveId, ExportFormat.Markdown, cancellationToken);
        if (!permitted.IsSuccess)
        {
            return Result<string>.Failure(permitted.Message, permitted.Error);
        }

        var summaryResult = await summaryService.GenerateAsync(caller, retrospectiveId, cancellationToken);
        if (!summaryResult.IsSuccess)
        {
            return Result<string>.Failure(summaryResult.Message, summaryResult.Error);
        }

        metrics.ExportGenerated("markdown");
        return Result<string>.Success(BuildMarkdown(summaryResult.Data!));
    }

    public async Task<Result<string>> ExportCsvAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var permitted = await EnsureExportPermittedAsync(caller, retrospectiveId, ExportFormat.Csv, cancellationToken);
        if (!permitted.IsSuccess)
        {
            return Result<string>.Failure(permitted.Message, permitted.Error);
        }

        var summaryResult = await summaryService.GenerateAsync(caller, retrospectiveId, cancellationToken);
        if (!summaryResult.IsSuccess)
        {
            return Result<string>.Failure(summaryResult.Message, summaryResult.Error);
        }

        metrics.ExportGenerated("csv");
        return Result<string>.Success(BuildCsv(summaryResult.Data!));
    }

    private async Task<Result<bool>> EnsureExportPermittedAsync(
        CallerContext caller,
        Guid retrospectiveId,
        ExportFormat format,
        CancellationToken cancellationToken)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<bool>.Failure(accessible.Message, accessible.Error);
        }

        var workspaceId = accessible.Data!.WorkspaceId;
        var plan = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => w.Plan)
            .SingleAsync(cancellationToken);
        return planService.EnsureExportAllowed(plan, format);
    }

    private static string BuildMarkdown(RetrospectiveSummaryDto summary)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"# Retrospective Summary: {summary.Session.Title}");
        builder.AppendLine();
        builder.AppendLine($"**Team:** {summary.Session.TeamName}");
        builder.AppendLine();
        builder.AppendLine($"**Date:** {summary.Session.Date:yyyy-MM-dd}");
        builder.AppendLine();
        builder.AppendLine($"**Participants:** {summary.Session.ParticipantCount}");
        builder.AppendLine();

        foreach (var category in summary.Categories)
        {
            AppendFeedbackSection(builder, CategoryHeading(category.Category), category.Items);
        }

        builder.AppendLine("## Discussion Highlights");
        builder.AppendLine();
        builder.AppendLine("### Most Voted");
        AppendHighlightList(builder, summary.DiscussionHighlights.MostVoted);
        builder.AppendLine("### Most Reacted");
        AppendHighlightList(builder, summary.DiscussionHighlights.MostReacted);
        builder.AppendLine("### Grouped Topics");
        if (summary.DiscussionHighlights.Groups.Count == 0)
        {
            builder.AppendLine("_No groups were created._");
            builder.AppendLine();
        }
        else
        {
            foreach (var group in summary.DiscussionHighlights.Groups)
            {
                builder.AppendLine($"#### {group.Title}");
                if (group.Items.Count == 0)
                {
                    builder.AppendLine("- _No feedback in this group._");
                }
                else
                {
                    foreach (var item in group.Items)
                    {
                        builder.AppendLine($"- {item.Content} — {item.AuthorDisplayName} (votes: {item.VoteCount}, reactions: {item.ReactionCount})");
                    }
                }

                builder.AppendLine();
            }
        }

        builder.AppendLine("## Agreed Action Items");
        builder.AppendLine();
        if (summary.ActionItems.Count == 0)
        {
            builder.AppendLine("_No action items were created._");
            builder.AppendLine();
        }
        else
        {
            foreach (var action in summary.ActionItems)
            {
                var due = action.DueDate.HasValue ? action.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "No due date";
                builder.AppendLine($"- [ ] {action.Description} — Owner: {action.AssignedToDisplayName ?? "Unassigned"} — Due: {due} — Status: {action.Status}");
            }

            builder.AppendLine();
        }

        builder.AppendLine("## Statistics");
        builder.AppendLine();
        builder.AppendLine($"- Total feedback items: {summary.Statistics.TotalFeedbackItems}");
        builder.AppendLine($"- Total votes: {summary.Statistics.TotalVotes}");
        builder.AppendLine($"- Total reactions: {summary.Statistics.TotalReactions}");
        builder.AppendLine($"- Number of groups: {summary.Statistics.GroupCount}");
        builder.AppendLine($"- Number of action items: {summary.Statistics.ActionItemCount}");
        builder.AppendLine($"- Number of participants: {summary.Statistics.ParticipantCount}");

        return builder.ToString();
    }

    private static void AppendFeedbackSection(StringBuilder builder, string heading, IReadOnlyList<FeedbackSummaryDto> items)
    {
        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        if (items.Count == 0)
        {
            builder.AppendLine("_No feedback._");
            builder.AppendLine();
            return;
        }

        foreach (var item in items)
        {
            var group = string.IsNullOrWhiteSpace(item.GroupTitle) ? string.Empty : $" [Group: {item.GroupTitle}]";
            builder.AppendLine($"- {item.Content} — {item.AuthorDisplayName}{group} (votes: {item.VoteCount}, reactions: {item.ReactionCount})");
        }

        builder.AppendLine();
    }

    private static void AppendHighlightList(StringBuilder builder, IReadOnlyList<FeedbackSummaryDto> items)
    {
        if (items.Count == 0)
        {
            builder.AppendLine("_None._");
            builder.AppendLine();
            return;
        }

        var index = 1;
        foreach (var item in items)
        {
            builder.AppendLine($"{index++}. {item.Content} — {item.AuthorDisplayName} (votes: {item.VoteCount}, reactions: {item.ReactionCount})");
        }

        builder.AppendLine();
    }

    private static string BuildCsv(RetrospectiveSummaryDto summary)
    {
        var builder = new StringBuilder();
        builder.AppendLine("RecordType,Id,Content,Category,Group,VoteCount,ReactionCount,Author,ActionItem,Owner,DueDate,Status");

        var allFeedback = summary.Categories
            .SelectMany(category => category.Items)
            .GroupBy(f => f.Id)
            .Select(g => g.First());

        foreach (var item in allFeedback)
        {
            AppendCsvRow(builder,
                "Feedback",
                item.Id.ToString(),
                item.Content,
                item.Category.ToString(),
                item.GroupTitle ?? string.Empty,
                item.VoteCount.ToString(CultureInfo.InvariantCulture),
                item.ReactionCount.ToString(CultureInfo.InvariantCulture),
                item.AuthorDisplayName,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty);
        }

        foreach (var action in summary.ActionItems)
        {
            AppendCsvRow(builder,
                "ActionItem",
                action.Id.ToString(),
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                action.Description,
                action.AssignedToDisplayName ?? string.Empty,
                action.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                action.Status.ToString());
        }

        return builder.ToString();
    }

    private static string CategoryHeading(FeedbackCategory category)
        => category switch
        {
            FeedbackCategory.WentWell => "What Went Well",
            FeedbackCategory.DidNotGoWell => "Challenges",
            FeedbackCategory.Improvement => "Improvement Opportunities",
            FeedbackCategory.Start => "Start",
            FeedbackCategory.Stop => "Stop",
            FeedbackCategory.Continue => "Continue",
            FeedbackCategory.Liked => "Liked",
            FeedbackCategory.Learned => "Learned",
            FeedbackCategory.Lacked => "Lacked",
            FeedbackCategory.LongedFor => "Longed For",
            _ => category.ToString()
        };

    private static void AppendCsvRow(StringBuilder builder, params string[] values)
    {
        builder.AppendLine(string.Join(",", values.Select(EscapeCsv)));
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
