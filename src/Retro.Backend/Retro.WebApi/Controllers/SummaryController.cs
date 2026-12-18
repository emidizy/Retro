using System.Text;
using Microsoft.AspNetCore.Mvc;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/retrospectives/{retrospectiveId:guid}")]
public sealed class SummaryController(
    ISummaryService summaryService,
    ISummaryShareService summaryShareService,
    IExportService exportService) : BaseController
{
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await summaryService.GenerateAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpGet("summary/share-options")]
    public async Task<IActionResult> GetShareOptions(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await summaryShareService.GetOptionsAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("summary/share")]
    public async Task<IActionResult> ShareSummary(
        Guid retrospectiveId,
        [FromBody] ShareSummaryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await summaryShareService.ShareAsync(Caller, retrospectiveId, request, cancellationToken);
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
