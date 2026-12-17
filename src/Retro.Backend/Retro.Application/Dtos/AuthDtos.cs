namespace Retro.Application.Dtos;

public sealed class UserProfileDto
{
    public Guid Id { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public string? ProfileImageUrl { get; init; }
}

public sealed class GoogleSignInRequest
{
    public required string IdToken { get; init; }
}

public sealed class DevSignInRequest
{
    public required string Email { get; init; }

    public required string DisplayName { get; init; }
}

public sealed class AuthResponse
{
    public required string Token { get; init; }

    public required UserProfileDto User { get; init; }
}

public sealed class AuthConfigResponse
{
    public string? GoogleClientId { get; init; }

    public bool DevLoginEnabled { get; init; }
}
