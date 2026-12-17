using Retro.Domain.Engagement.Enums;

namespace Retro.Application.Engagement.Dtos;

public sealed class AddReactionRequest
{
    public ReactionType ReactionType { get; init; }
}
