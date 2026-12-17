using Microsoft.AspNetCore.Diagnostics;
using Retro.Application.Common;

namespace Retro.WebApi.Middleware;

public sealed class ExceptionHandler(ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "An unexpected error occurred. RequestId: {RequestId}",
            httpContext.TraceIdentifier);

        var response = Result<string>.Failure("An unexpected error occurred.");
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }
}
