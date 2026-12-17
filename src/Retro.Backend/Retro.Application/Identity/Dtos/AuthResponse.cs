namespace Retro.Application.Identity.Dtos;

public sealed class AuthResponse
{
    public required string Token { get; init; }

    public required UserProfileDto User { get; init; }
}
