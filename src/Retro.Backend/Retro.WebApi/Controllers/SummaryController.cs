using System.Text;
using Microsoft.AspNetCore.Mvc;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/retrospectives/{retrospectiveId:guid}")]
public sealed class SummaryController(
    ISummaryService summaryService,
    IExportService exportService) : BaseController
{
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await summaryService.GenerateAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpGet("export/markdown")]
    public async Task<IActionResult> ExportMarkdown(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await exportService.ExportMarkdownAsync(Caller, retrospectiveId, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result);
        }

        return Content(result.Data!, "text/markdown; charset=utf-8", Encoding.UTF8);
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await exportService.ExportCsvAsync(Caller, retrospectiveId, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result);
        }

        return Content(result.Data!, "text/csv; charset=utf-8", Encoding.UTF8);
    }
}
