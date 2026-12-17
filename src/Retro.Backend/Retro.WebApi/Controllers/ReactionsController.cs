using Microsoft.AspNetCore.Mvc;
using Retro.Application.Engagement.Dtos;
using Retro.Application.Engagement.Interfaces;
using Retro.Domain.Engagement.Enums;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class ReactionsController(IReactionService reactionService) : BaseController
{
    [HttpPost("feedback/{feedbackId:guid}/reactions")]
    public async Task<IActionResult> AddReaction(Guid feedbackId, [FromBody] AddReactionRequest request, CancellationToken cancellationToken)
    {
        var result = await reactionService.AddAsync(Caller, feedbackId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpDelete("feedback/{feedbackId:guid}/reactions/{type}")]
    public async Task<IActionResult> RemoveReaction(Guid feedbackId, ReactionType type, CancellationToken cancellationToken)
    {
        var result = await reactionService.RemoveAsync(Caller, feedbackId, type, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
