using Microsoft.AspNetCore.Mvc;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api")]
public sealed class GroupsController(IGroupService groupService) : BaseController
{
    [HttpPost("retrospectives/{retrospectiveId:guid}/groups")]
    public async Task<IActionResult> CreateGroup(Guid retrospectiveId, [FromBody] CreateFeedbackGroupRequest request, CancellationToken cancellationToken)
    {
        var result = await groupService.CreateAsync(Caller, retrospectiveId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpPut("groups/{groupId:guid}")]
    public async Task<IActionResult> UpdateGroup(Guid groupId, [FromBody] UpdateFeedbackGroupRequest request, CancellationToken cancellationToken)
    {
        var result = await groupService.UpdateAsync(Caller, groupId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("groups/{groupId:guid}")]
    public async Task<IActionResult> DeleteGroup(Guid groupId, CancellationToken cancellationToken)
    {
        var result = await groupService.DeleteAsync(Caller, groupId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("groups/{groupId:guid}/feedback")]
    public async Task<IActionResult> AddFeedback(Guid groupId, [FromBody] AddFeedbackToGroupRequest request, CancellationToken cancellationToken)
    {
        var result = await groupService.AddFeedbackAsync(Caller, groupId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("feedback/{feedbackId:guid}/group-with")]
    public async Task<IActionResult> GroupWith(Guid feedbackId, [FromBody] GroupWithFeedbackRequest request, CancellationToken cancellationToken)
    {
        var result = await groupService.GroupWithAsync(Caller, feedbackId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
