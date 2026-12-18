using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;

namespace Retro.Infrastructure.Notifications;

public sealed class BrevoEmailSender(
    HttpClient httpClient,
    IOptions<BrevoOptions> brevoOptions,
    ILogger<BrevoEmailSender> logger) : IEmailSender
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var apiKey = brevoOptions.Value.ApiKey?.Trim();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Brevo:ApiKey is not configured.");
        }

        var payload = new BrevoSendEmailRequest(
            new BrevoSender(message.FromName, message.FromAddress),
            [new BrevoRecipient(message.ToEmail, message.ToDisplayName)],
            message.Subject,
            message.TextBody);

        var endpoint = string.IsNullOrWhiteSpace(brevoOptions.Value.Endpoint)
            ? BrevoOptions.DefaultEndpoint
            : brevoOptions.Value.Endpoint;
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(endpoint, UriKind.Absolute));
        request.Headers.TryAddWithoutValidation("api-key", apiKey);
        request.Headers.Accept.ParseAdd("application/json");
        request.Content = JsonContent.Create(payload, options: JsonOptions);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            var error = string.IsNullOrWhiteSpace(responseBody)
                ? $"Brevo email delivery failed with status {(int)response.StatusCode}."
                : $"Brevo email delivery failed with status {(int)response.StatusCode}: {Truncate(responseBody, 500)}";
            logger.LogWarning(
                "Brevo rejected email delivery to {ToEmail} with status {StatusCode}.",
                message.ToEmail,
                (int)response.StatusCode);
            throw new InvalidOperationException(error);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Brevo email delivery request failed for {ToEmail}.", message.ToEmail);
            throw;
        }
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private sealed record BrevoSendEmailRequest(
        BrevoSender Sender,
        IReadOnlyList<BrevoRecipient> To,
        string Subject,
        string TextContent);

    private sealed record BrevoSender(string Name, string Email);

    private sealed record BrevoRecipient(string Email, string Name);
}
