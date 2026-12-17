using Microsoft.AspNetCore.Mvc;
using Retro.Application.ActionItems.Dtos;
using Retro.Application.ActionItems.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class ActionItemsController(IActionItemService actionItemService) : BaseController
{
    [HttpGet("retrospectives/{retrospectiveId:guid}/actions")]
    public async Task<IActionResult> GetActions(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await actionItemService.GetActionsAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("retrospectives/{retrospectiveId:guid}/actions")]
    public async Task<IActionResult> CreateAction(Guid retrospectiveId, [FromBody] CreateActionItemRequest request, CancellationToken cancellationToken)
    {
        var result = await actionItemService.CreateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPut("actions/{actionId:guid}")]
    public async Task<IActionResult> UpdateAction(Guid actionId, [FromBody] UpdateActionItemRequest request, CancellationToken cancellationToken)
    {
        var result = await actionItemService.UpdateAsync(Caller, actionId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("actions/{actionId:guid}")]
    public async Task<IActionResult> DeleteAction(Guid actionId, CancellationToken cancellationToken)
    {
        var result = await actionItemService.DeleteAsync(Caller, actionId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
