namespace Retro.Application.Dtos.Auth;

public sealed class UserProfileDto
{
    public Guid Id { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public string? ProfileImageUrl { get; init; }
}
