using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Retrospectives;

public sealed class UpdateRetrospectiveRequest
{
    public string? Title { get; init; }

    public RetrospectiveTemplate? TemplateType { get; init; }

    public int? VotesPerParticipant { get; init; }
}
