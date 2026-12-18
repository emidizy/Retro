namespace Retro.Application.Notifications.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; init; } = "notifications@retro.local";

    public string FromName { get; init; } = "Retro";

    public string PublicBaseUrl { get; init; } = "http://localhost:5152";
}
