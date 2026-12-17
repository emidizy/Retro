using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;

namespace Retro.Application.Summaries.Interfaces;

public interface ISummaryService
{
    Task<Result<RetrospectiveSummaryDto>> GenerateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);
}
