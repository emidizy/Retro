namespace Retro.Application.Retrospectives.Dtos;

public sealed class JoinRetrospectiveRequest
{
    public string? DisplayName { get; init; }

    public bool IsAnonymous { get; init; }
}
