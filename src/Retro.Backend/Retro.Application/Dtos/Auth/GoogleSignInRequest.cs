namespace Retro.Application.Dtos.Auth;

public sealed class GoogleSignInRequest
{
    public required string IdToken { get; init; }
}
