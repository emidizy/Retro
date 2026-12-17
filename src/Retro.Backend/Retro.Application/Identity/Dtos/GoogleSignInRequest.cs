namespace Retro.Application.Identity.Dtos;

public sealed class GoogleSignInRequest
{
    public required string IdToken { get; init; }
}
