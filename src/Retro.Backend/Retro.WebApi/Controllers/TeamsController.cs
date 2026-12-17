using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.Application.Teams.Dtos;
using Retro.Application.Teams.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/teams")]
public sealed class TeamsController(ITeamService teamService) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetTeams(CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<List<TeamDto>>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await teamService.ListTeamsAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTeam([FromBody] CreateTeamRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<TeamDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await teamService.CreateTeamAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpGet("{teamId:guid}")]
    public async Task<IActionResult> GetTeam(Guid teamId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<TeamDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await teamService.GetTeamAsync(userId, teamId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("{teamId:guid}")]
    public async Task<IActionResult> UpdateTeam(Guid teamId, [FromBody] UpdateTeamRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<TeamDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await teamService.UpdateTeamAsync(userId, teamId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("{teamId:guid}")]
    public async Task<IActionResult> DeleteTeam(Guid teamId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<bool>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await teamService.DeleteTeamAsync(userId, teamId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
