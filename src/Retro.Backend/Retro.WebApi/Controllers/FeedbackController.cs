using Microsoft.AspNetCore.Mvc;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class FeedbackController(IFeedbackService feedbackService) : BaseController
{
    [HttpGet("retrospectives/{retrospectiveId:guid}/feedback")]
    public async Task<IActionResult> GetFeedback(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await feedbackService.GetFeedbackAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("retrospectives/{retrospectiveId:guid}/feedback")]
    public async Task<IActionResult> CreateFeedback(Guid retrospectiveId, [FromBody] CreateFeedbackRequest request, CancellationToken cancellationToken)
    {
        var result = await feedbackService.CreateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPut("feedback/{feedbackId:guid}")]
    public async Task<IActionResult> UpdateFeedback(Guid feedbackId, [FromBody] UpdateFeedbackRequest request, CancellationToken cancellationToken)
    {
        var result = await feedbackService.UpdateAsync(Caller, feedbackId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("feedback/{feedbackId:guid}")]
    public async Task<IActionResult> DeleteFeedback(Guid feedbackId, CancellationToken cancellationToken)
    {
        var result = await feedbackService.DeleteAsync(Caller, feedbackId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("feedback/{feedbackId:guid}/move")]
    public async Task<IActionResult> MoveFeedback(Guid feedbackId, [FromBody] MoveFeedbackRequest request, CancellationToken cancellationToken)
    {
        var result = await feedbackService.MoveAsync(Caller, feedbackId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("feedback/{feedbackId:guid}/privacy")]
    public async Task<IActionResult> SetFeedbackPrivacy(Guid feedbackId, [FromBody] SetFeedbackPrivacyRequest request, CancellationToken cancellationToken)
    {
        var result = await feedbackService.SetPrivacyAsync(Caller, feedbackId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
