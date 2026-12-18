namespace Retro.Application.Notifications.Options;

public sealed class BrevoOptions
{
    public const string SectionName = "Brevo";

    public const string DefaultEndpoint = "https://api.brevo.com/v3/smtp/email";

    public string ApiKey { get; init; } = string.Empty;

    public string Endpoint { get; init; } = DefaultEndpoint;
}
