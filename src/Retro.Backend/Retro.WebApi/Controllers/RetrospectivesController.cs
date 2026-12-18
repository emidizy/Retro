using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/retrospectives")]
public sealed class RetrospectivesController(IRetrospectiveService retrospectiveService) : BaseController
{
    [HttpGet("~/api/teams/{teamId:guid}/retrospectives")]
    public async Task<IActionResult> ListByTeam(Guid teamId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<List<RetrospectiveDto>>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await retrospectiveService.ListByTeamAsync(userId, teamId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("~/api/teams/{teamId:guid}/retrospectives")]
    public async Task<IActionResult> Create(Guid teamId, [FromBody] CreateRetrospectiveRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<RetrospectiveDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await retrospectiveService.CreateAsync(userId, teamId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpGet("{retrospectiveId:guid}")]
    public async Task<IActionResult> Get(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.GetAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("{retrospectiveId:guid}")]
    public async Task<IActionResult> Update(Guid retrospectiveId, [FromBody] UpdateRetrospectiveRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<RetrospectiveDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await retrospectiveService.UpdateAsync(userId, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/start")]
    public async Task<IActionResult> Start(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.StartAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/ice-breaker")]
    public async Task<IActionResult> StartIceBreaker(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.StartIceBreakerAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/ice-breaker/next-topic")]
    public async Task<IActionResult> NextIceBreakerTopic(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.NextIceBreakerTopicAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/ice-breaker/next-speaker")]
    public async Task<IActionResult> NextIceBreakerSpeaker(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.NextIceBreakerSpeakerAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/discuss")]
    public async Task<IActionResult> MoveToDiscussion(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.MoveToDiscussionAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/complete")]
    public async Task<IActionResult> Complete(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.CompleteAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/lock")]
    public async Task<IActionResult> LockFeedback(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.SetFeedbackLockedAsync(Caller, retrospectiveId, true, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/unlock")]
    public async Task<IActionResult> UnlockFeedback(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.SetFeedbackLockedAsync(Caller, retrospectiveId, false, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("{retrospectiveId:guid}/review-state")]
    public async Task<IActionResult> UpdateReviewState(Guid retrospectiveId, [FromBody] UpdateReviewStateRequest request, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.SetReviewStateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpGet("{retrospectiveId:guid}/participants")]
    public async Task<IActionResult> GetParticipants(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.GetParticipantsAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/join")]
    public async Task<IActionResult> Join(Guid retrospectiveId, [FromBody] JoinRetrospectiveRequest request, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.JoinAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{retrospectiveId:guid}/invitation")]
    public async Task<IActionResult> GenerateInvitation(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.GenerateInvitationAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("{retrospectiveId:guid}/invitation")]
    public async Task<IActionResult> RevokeInvitation(Guid retrospectiveId, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.RevokeInvitationAsync(Caller, retrospectiveId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
