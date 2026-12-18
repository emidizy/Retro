namespace Retro.Application.Outbox.Options;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    public int BatchSize { get; init; } = 50;

    public int MaxAttempts { get; init; } = 5;

    public int MaxConcurrency { get; init; } = 5;

    public int PollIntervalSeconds { get; init; } = 5;

    public int RetryDelaySeconds { get; init; } = 30;
}
