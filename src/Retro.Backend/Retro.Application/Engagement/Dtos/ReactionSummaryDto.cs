using Retro.Domain.Engagement.Enums;

namespace Retro.Application.Engagement.Dtos;

public sealed class ReactionSummaryDto
{
    public ReactionType ReactionType { get; init; }

    public int Count { get; init; }

    public bool ReactedByMe { get; init; }
}
