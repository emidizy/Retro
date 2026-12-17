using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.WebApi.Authentication;

namespace Retro.WebApi.Controllers;

[ApiController]
public abstract class BaseController : ControllerBase
{
    protected CallerContext Caller => User.ToCallerContext();

    [NonAction]
    public new IActionResult Ok() => StatusCode(StatusCodes.Status200OK, Result<object>.Success(null));

    [NonAction]
    public IActionResult Ok<T>(Result<T> result) => StatusCode(StatusCodes.Status200OK, result);

    [NonAction]
    public IActionResult Created<T>(Result<T> result) => StatusCode(StatusCodes.Status201Created, result);

    [NonAction]
    public IActionResult Failure<T>(Result<T> result)
        => result.Error switch
        {
            ResultError.NotFound => StatusCode(StatusCodes.Status404NotFound, result),
            ResultError.Conflict => StatusCode(StatusCodes.Status409Conflict, result),
            ResultError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, result),
            ResultError.Unauthorized => StatusCode(StatusCodes.Status401Unauthorized, result),
            _ => StatusCode(StatusCodes.Status400BadRequest, result)
        };
}
