namespace Retro.Application.Notifications.Models;

public sealed record EmailMessage(
    string ToEmail,
    string ToDisplayName,
    string FromAddress,
    string Subject,
    string TextBody,
    string FromName = "Retro");
