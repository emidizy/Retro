using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Retrospectives;

public sealed class CreateRetrospectiveRequest
{
    public required string Title { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; } = RetrospectiveTemplate.Classic;
}
