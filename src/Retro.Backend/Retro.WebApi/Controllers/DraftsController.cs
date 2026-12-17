using Microsoft.AspNetCore.Mvc;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class DraftsController(IDraftService draftService) : BaseController
{
    [HttpGet("retrospectives/{retrospectiveId:guid}/drafts")]
    public async Task<IActionResult> ListDrafts(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await draftService.ListAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("retrospectives/{retrospectiveId:guid}/drafts")]
    public async Task<IActionResult> CreateDraft(
        Guid retrospectiveId,
        [FromBody] CreateDraftRequest request,
        CancellationToken cancellationToken)
    {
        var result = await draftService.CreateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPut("drafts/{draftId:guid}")]
    public async Task<IActionResult> UpdateDraft(
        Guid draftId,
        [FromBody] UpdateDraftRequest request,
        CancellationToken cancellationToken)
    {
        var result = await draftService.UpdateAsync(Caller, draftId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("drafts/{draftId:guid}")]
    public async Task<IActionResult> DeleteDraft(Guid draftId, CancellationToken cancellationToken)
    {
        var result = await draftService.DeleteAsync(Caller, draftId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("drafts/{draftId:guid}/publish")]
    public async Task<IActionResult> PublishDraft(Guid draftId, CancellationToken cancellationToken)
    {
        var result = await draftService.PublishAsync(Caller, draftId, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPost("retrospectives/{retrospectiveId:guid}/drafts/publish-all")]
    public async Task<IActionResult> PublishAllDrafts(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await draftService.PublishAllAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
