using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Dtos;

public sealed class UpdateRetrospectiveRequest
{
    public string? Title { get; init; }

    public RetrospectiveTemplate? TemplateType { get; init; }

    public int? VotesPerParticipant { get; init; }
}
