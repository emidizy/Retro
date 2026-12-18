namespace Retro.Application.Identity.Dtos;

public sealed class AuthConfigResponse
{
    public string? GoogleClientId { get; init; }

    public bool DevLoginEnabled { get; init; }

    public string? SupportEmail { get; init; }

    public int AccountRetentionDays { get; init; }
}
