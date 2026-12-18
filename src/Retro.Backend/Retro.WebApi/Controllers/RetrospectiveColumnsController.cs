using Microsoft.AspNetCore.Mvc;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class RetrospectiveColumnsController(IRetrospectiveColumnService columnService) : BaseController
{
    [HttpPost("retrospectives/{retrospectiveId:guid}/columns")]
    public async Task<IActionResult> Create(
        Guid retrospectiveId,
        [FromBody] CreateColumnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await columnService.CreateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPut("columns/{columnId:guid}")]
    public async Task<IActionResult> Rename(
        Guid columnId,
        [FromBody] UpdateColumnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await columnService.RenameAsync(Caller, columnId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("columns/{columnId:guid}")]
    public async Task<IActionResult> Delete(Guid columnId, CancellationToken cancellationToken)
    {
        var result = await columnService.DeleteAsync(Caller, columnId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("retrospectives/{retrospectiveId:guid}/columns/order")]
    public async Task<IActionResult> Reorder(
        Guid retrospectiveId,
        [FromBody] ReorderColumnsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await columnService.ReorderAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
