using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;

namespace Retro.Application.Summaries.Interfaces;

public interface ISummaryShareService
{
    Task<Result<SummaryShareOptionsResponse>> GetOptionsAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<SummaryShareOptionsResponse>> ShareAsync(
        CallerContext caller,
        Guid retrospectiveId,
        ShareSummaryRequest request,
        CancellationToken cancellationToken = default);
}
