namespace Retro.Application.Dtos.Retrospectives;

public sealed class JoinRetrospectiveRequest
{
    public string? DisplayName { get; init; }

    public bool IsAnonymous { get; init; }
}
