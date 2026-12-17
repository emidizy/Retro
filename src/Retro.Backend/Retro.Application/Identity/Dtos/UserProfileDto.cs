namespace Retro.Application.Identity.Dtos;

public sealed class UserProfileDto
{
    public Guid Id { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public string? ProfileImageUrl { get; init; }
}
