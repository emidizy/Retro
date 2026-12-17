namespace Retro.Application.Dtos.Auth;

public sealed class DevSignInRequest
{
    public required string Email { get; init; }

    public required string DisplayName { get; init; }
}
