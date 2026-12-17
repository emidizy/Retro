using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Reactions;

public sealed class AddReactionRequest
{
    public ReactionType ReactionType { get; init; }
}
