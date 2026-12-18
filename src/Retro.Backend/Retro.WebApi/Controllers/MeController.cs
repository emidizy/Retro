using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.Application.Identity.Dtos;
using Retro.Application.Identity.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/me")]
public sealed class MeController(IAuthService authService) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<UserProfileDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await authService.GetMeAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("close")]
    public async Task<IActionResult> CloseAccount(CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<bool>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await authService.CloseAccountAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
