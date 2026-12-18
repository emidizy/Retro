namespace Retro.Application.Outbox.Messages;

public sealed record SendEmailOutboxMessage(
    string ToEmail,
    string ToDisplayName,
    string FromAddress,
    string Subject,
    string TextBody) : IOutboxMessage
{
    public static string MessageType => "email.send";
}
