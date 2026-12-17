namespace Retro.Application.Identity.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public string EncryptionKey { get; init; } = string.Empty;

    public int ClockSkewMinutes { get; init; } = 1;

    public int ExpiryHours { get; init; } = 24;
}
