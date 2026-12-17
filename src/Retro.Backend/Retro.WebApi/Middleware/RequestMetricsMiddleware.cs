using System.Diagnostics;
using Microsoft.AspNetCore.Routing;
using Retro.Application.Observability.Interfaces;

namespace Retro.WebApi.Middleware;

public sealed class RequestMetricsMiddleware(RequestDelegate next, IRetroMetrics metrics)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(startedAt);
            var endpoint = context.GetEndpoint() as RouteEndpoint;
            var route = endpoint?.RoutePattern.RawText ?? "unmatched";
            metrics.HttpRequestCompleted(
                context.Request.Method,
                route,
                context.Response.StatusCode,
                elapsed.TotalMilliseconds);
        }
    }
}
