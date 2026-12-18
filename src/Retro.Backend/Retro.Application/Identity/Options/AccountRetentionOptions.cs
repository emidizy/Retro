namespace Retro.Application.Identity.Options;

public sealed class AccountRetentionOptions
{
    public const string SectionName = "AccountRetention";
    public const int DefaultClosedAccountRetentionDays = 90;

    public int ClosedAccountRetentionDays { get; set; } = DefaultClosedAccountRetentionDays;
}
