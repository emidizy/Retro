using Retro.Application.Common;
using Retro.Application.Engagement.Dtos;
using Retro.Domain.Engagement.Enums;

namespace Retro.Application.Engagement.Interfaces;

public interface IReactionService
{
    Task<Result<ReactionSummaryDto>> AddAsync(CallerContext caller, Guid feedbackId, AddReactionRequest request, CancellationToken cancellationToken = default);

    Task<Result<ReactionSummaryDto>> RemoveAsync(CallerContext caller, Guid feedbackId, ReactionType reactionType, CancellationToken cancellationToken = default);
}
