using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Identity.Dtos;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Options;
using Retro.WebApi.RateLimiting;

namespace Retro.WebApi.Controllers;

[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(
    IAuthService authService,
    IConfiguration configuration,
    IHostEnvironment environment,
    IOptions<AccountRetentionOptions> accountRetentionOptions) : BaseController
{
    [AllowAnonymous]
    [HttpGet("config")]
    public IActionResult GetConfig()
    {
        var response = new AuthConfigResponse
        {
            GoogleClientId = configuration["Authentication:Google:ClientId"],
            DevLoginEnabled = IsDevLoginEnabled(),
            SupportEmail = configuration["Support:Email"],
            AccountRetentionDays = accountRetentionOptions.Value.ClosedAccountRetentionDays
        };

        return Ok(Result<AuthConfigResponse>.Success(response));
    }

    [AllowAnonymous]
    [HttpPost("google")]
    public async Task<IActionResult> GoogleSignIn([FromBody] GoogleSignInRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.GoogleSignInAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [AllowAnonymous]
    [HttpPost("dev")]
    public async Task<IActionResult> DevSignIn([FromBody] DevSignInRequest request, CancellationToken cancellationToken)
    {
        if (!IsDevLoginEnabled())
        {
            return Failure(Result<AuthResponse>.Failure("Development sign-in is disabled.", ResultError.Forbidden));
        }

        var result = await authService.DevSignInAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    private bool IsDevLoginEnabled()
        => configuration.GetValue<bool>("Authentication:DevLogin:Enabled") &&
           (environment.IsDevelopment() || environment.IsEnvironment("Testing"));
}
