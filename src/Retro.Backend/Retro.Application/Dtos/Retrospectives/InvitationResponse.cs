namespace Retro.Application.Dtos.Retrospectives;

public sealed class InvitationResponse
{
    public required string Token { get; init; }

    public DateTime ExpiresAt { get; init; }
}
