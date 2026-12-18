using Microsoft.AspNetCore.Mvc;
using Retro.Application.Workspaces.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/plans")]
public sealed class PlansController(IPlanService planService) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await planService.GetPlanLimitsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
