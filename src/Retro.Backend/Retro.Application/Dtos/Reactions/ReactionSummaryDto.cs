using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Reactions;

public sealed class ReactionSummaryDto
{
    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }

    public bool ReactedByMe { get; init; }
}
