using Retro.Domain.Common;

namespace Retro.Domain.Identity.Entities;

public sealed class User : BaseEntity
{
    private User()
    {
    }

    public User(
        string email,
        string displayName,
        string? profileImageUrl,
        string externalProvider,
        string externalProviderId)
    {
        Email = email.Trim();
        DisplayName = displayName.Trim();
        ProfileImageUrl = profileImageUrl;
        ExternalProvider = externalProvider;
        ExternalProviderId = externalProviderId;
    }

    public string Email { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    public string? ProfileImageUrl { get; private set; }

    public string ExternalProvider { get; private set; } = null!;

    public string ExternalProviderId { get; private set; } = null!;

    public void UpdateProfile(string displayName, string? profileImageUrl)
    {
        DisplayName = displayName.Trim();
        ProfileImageUrl = profileImageUrl;
        Touch();
    }

    public void LinkExternalProvider(string provider, string providerId)
    {
        ExternalProvider = provider;
        ExternalProviderId = providerId;
        Touch();
    }
}
