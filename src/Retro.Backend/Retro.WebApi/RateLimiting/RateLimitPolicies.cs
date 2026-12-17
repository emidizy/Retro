namespace Retro.WebApi.RateLimiting;

public static class RateLimitPolicies
{
    public const string Auth = "auth";

    public const string InvitationJoin = "invitation-join";

    public const string HubConnections = "hub-connections";

    public const int AuthPermitLimit = 10;

    public const int InvitationPermitLimit = 20;

    public const int HubConnectionPermitLimit = 300;
}
