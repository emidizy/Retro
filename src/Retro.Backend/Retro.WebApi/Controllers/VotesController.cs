using Microsoft.AspNetCore.Mvc;
using Retro.Application.Engagement.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class VotesController(IVoteService voteService) : BaseController
{
    [HttpPost("feedback/{feedbackId:guid}/votes")]
    public async Task<IActionResult> AddVote(Guid feedbackId, CancellationToken cancellationToken)
    {
        var result = await voteService.AddAsync(Caller, feedbackId, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpDelete("feedback/{feedbackId:guid}/votes")]
    public async Task<IActionResult> RemoveVote(Guid feedbackId, CancellationToken cancellationToken)
    {
        var result = await voteService.RemoveAsync(Caller, feedbackId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
