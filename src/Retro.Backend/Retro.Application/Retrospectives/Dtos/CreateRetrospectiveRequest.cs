using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Dtos;

public sealed class CreateRetrospectiveRequest
{
    public required string Title { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; } = RetrospectiveTemplate.Classic;
}
