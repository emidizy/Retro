using System.Collections.Concurrent;
using System.Text;
using Retro.Application.Observability.Interfaces;

namespace Retro.Infrastructure.Observability.Services;

public sealed class RetroMetrics : IRetroMetrics
{
    private const string MetricPrefix = "retro_";

    private readonly ConcurrentDictionary<string, CounterSeries> _counters = new();
    private readonly ConcurrentDictionary<string, DurationSeries> _durations = new();
    private long _activeSignalRConnections;

    public void AuthSignedIn(string provider, bool isNewUser)
        => Increment("auth_signins_total", ("provider", provider), ("new_user", isNewUser ? "true" : "false"));

    public void WorkspaceCreated() => Increment("workspaces_created_total");

    public void WorkspaceMemberAdded() => Increment("workspace_members_added_total");

    public void WorkspaceMemberRemoved() => Increment("workspace_members_removed_total");

    public void WorkspacePlanChanged(string plan) => Increment("workspace_plan_changes_total", ("plan", plan));

    public void TeamCreated() => Increment("teams_created_total");

    public void TeamUpdated() => Increment("teams_updated_total");

    public void TeamDeleted() => Increment("teams_deleted_total");

    public void RetrospectiveCreated() => Increment("retrospectives_created_total");

    public void RetrospectiveStatusChanged(string status) => Increment("retrospective_status_changes_total", ("status", status));

    public void InvitationGenerated() => Increment("invitations_generated_total");

    public void InvitationRevoked() => Increment("invitations_revoked_total");

    public void ParticipantJoined(bool isFacilitator, bool isAnonymous)
        => Increment(
            "participants_joined_total",
            ("role", isFacilitator ? "facilitator" : "participant"),
            ("anonymous", isAnonymous ? "true" : "false"));

    public void FeedbackCreated(bool isAnonymous) => Increment("feedback_created_total", ("anonymous", isAnonymous ? "true" : "false"));

    public void FeedbackUpdated() => Increment("feedback_updated_total");

    public void FeedbackDeleted() => Increment("feedback_deleted_total");

    public void FeedbackMoved() => Increment("feedback_moved_total");

    public void FeedbackGrouped() => Increment("feedback_grouped_total");

    public void FeedbackGroupCreated() => Increment("feedback_groups_created_total");

    public void FeedbackGroupUpdated() => Increment("feedback_groups_updated_total");

    public void FeedbackGroupDeleted() => Increment("feedback_groups_deleted_total");

    public void ReactionAdded() => Increment("reactions_added_total");

    public void ReactionRemoved() => Increment("reactions_removed_total");

    public void VoteAdded() => Increment("votes_added_total");

    public void VoteRemoved() => Increment("votes_removed_total");

    public void ActionItemCreated() => Increment("action_items_created_total");

    public void ActionItemUpdated() => Increment("action_items_updated_total");

    public void ActionItemDeleted() => Increment("action_items_deleted_total");

    public void SummaryGenerated() => Increment("summaries_generated_total");

    public void ExportGenerated(string format) => Increment("exports_generated_total", ("format", format));

    public void HttpRequestCompleted(string method, string endpoint, int statusCode, double durationMilliseconds)
    {
        Increment(
            "http_requests_total",
            ("method", method),
            ("endpoint", endpoint),
            ("status_code", statusCode.ToString()));
        Observe(
            "http_request_duration_seconds",
            durationMilliseconds / 1000d,
            ("method", method),
            ("endpoint", endpoint));
    }

    public void SignalRConnected() => Interlocked.Increment(ref _activeSignalRConnections);

    public void SignalRDisconnected() => Interlocked.Decrement(ref _activeSignalRConnections);

    public string RenderPrometheus()
    {
        var builder = new StringBuilder();

        foreach (var group in _counters.Values.GroupBy(x => x.Name).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            builder.AppendLine($"# TYPE {group.Key} counter");
            foreach (var series in group.OrderBy(x => FormatLabels(x.Labels), StringComparer.Ordinal))
            {
                builder.AppendLine($"{group.Key}{FormatLabels(series.Labels)} {Interlocked.Read(ref series.Value)}");
            }
        }

        foreach (var group in _durations.Values.GroupBy(x => x.Name).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            builder.AppendLine($"# TYPE {group.Key} summary");
            foreach (var series in group.OrderBy(x => FormatLabels(x.Labels), StringComparer.Ordinal))
            {
                double totalSeconds;
                long count;
                lock (series)
                {
                    totalSeconds = series.TotalSeconds;
                    count = series.Count;
                }

                var labels = FormatLabels(series.Labels);
                builder.AppendLine($"{group.Key}_sum{labels} {totalSeconds.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture)}");
                builder.AppendLine($"{group.Key}_count{labels} {count}");
            }
        }

        builder.AppendLine("# TYPE retro_signalr_connections_active gauge");
        builder.AppendLine($"retro_signalr_connections_active {Interlocked.Read(ref _activeSignalRConnections)}");
        return builder.ToString();
    }

    private void Increment(string name, params (string Key, string Value)[] labels)
    {
        var metricName = MetricPrefix + name;
        var normalized = NormalizeLabels(labels);
        var key = BuildKey(metricName, normalized);
        var series = _counters.GetOrAdd(key, _ => new CounterSeries(metricName, normalized));
        Interlocked.Increment(ref series.Value);
    }

    private void Observe(string name, double seconds, params (string Key, string Value)[] labels)
    {
        var metricName = MetricPrefix + name;
        var normalized = NormalizeLabels(labels);
        var key = BuildKey(metricName, normalized);
        var series = _durations.GetOrAdd(key, _ => new DurationSeries(metricName, normalized));
        lock (series)
        {
            series.TotalSeconds += seconds;
            series.Count++;
        }
    }

    private static KeyValuePair<string, string>[] NormalizeLabels((string Key, string Value)[] labels)
        => labels
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new KeyValuePair<string, string>(x.Key, x.Value))
            .ToArray();

    private static string BuildKey(string name, KeyValuePair<string, string>[] labels)
        => $"{name}|{string.Join("|", labels.Select(x => $"{x.Key}={x.Value}"))}";

    private static string FormatLabels(KeyValuePair<string, string>[] labels)
        => labels.Length == 0
            ? string.Empty
            : "{" + string.Join(",", labels.Select(x => $"{x.Key}=\"{EscapeLabelValue(x.Value)}\"")) + "}";

    private static string EscapeLabelValue(string value)
        => value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

    private sealed class CounterSeries(string name, KeyValuePair<string, string>[] labels)
    {
        public string Name { get; } = name;

        public KeyValuePair<string, string>[] Labels { get; } = labels;

        public long Value;
    }

    private sealed class DurationSeries(string name, KeyValuePair<string, string>[] labels)
    {
        public string Name { get; } = name;

        public KeyValuePair<string, string>[] Labels { get; } = labels;

        public double TotalSeconds;

        public long Count;
    }
}
