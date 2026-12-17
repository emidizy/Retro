using Retro.Application.Common;

namespace Retro.Application.Engagement.Interfaces;

public interface IVoteService
{
    Task<Result<int>> AddAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);

    Task<Result<int>> RemoveAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);
}
