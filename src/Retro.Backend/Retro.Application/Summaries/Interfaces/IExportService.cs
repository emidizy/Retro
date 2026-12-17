using Retro.Application.Common;

namespace Retro.Application.Summaries.Interfaces;

public interface IExportService
{
    Task<Result<string>> ExportMarkdownAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<string>> ExportCsvAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);
}
