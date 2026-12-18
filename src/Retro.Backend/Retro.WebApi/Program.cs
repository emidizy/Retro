using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Retro.Application.Common;
using Retro.Application.Identity.Options;
using Retro.Application.Realtime.Interfaces;
using Retro.Infrastructure.Extensions;
using Retro.Infrastructure.Observability.Services;
using Retro.WebApi.Automation;
using Retro.WebApi.Hubs;
using Retro.WebApi.Middleware;
using Retro.WebApi.Authorization;
using Retro.WebApi.RateLimiting;
using Retro.WebApi.Realtime;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole();
}

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

builder.Services
    .AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddSingleton<RetroConnectionRegistry>();
builder.Services.AddScoped<IRetrospectiveNotifier, SignalRRetrospectiveNotifier>();
builder.Services.AddHostedService<AccountRetentionWorker>();
builder.Services.AddHostedService<OutboxWorker>();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddHealthChecks();
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = RateLimitPolicies.AuthPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy(RateLimitPolicies.InvitationJoin, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = RateLimitPolicies.InvitationPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy(RateLimitPolicies.HubConnections, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = RateLimitPolicies.HubConnectionPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException($"Missing configuration for {JwtOptions.SectionName}.");

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.EncryptionKey) || jwtOptions.EncryptionKey.Length < 32)
{
    throw new InvalidOperationException("Jwt:EncryptionKey must be at least 32 characters.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            TokenDecryptionKey = new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(jwtOptions.EncryptionKey))),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(jwtOptions.ClockSkewMinutes)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                if (!Guid.TryParse(subject, out var userId))
                {
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<IRetroDbContext>();
                var active = await db.Users
                    .AsNoTracking()
                    .AnyAsync(user => user.Id == userId && user.ClosedAt == null);
                if (!active)
                {
                    context.Fail("This account is closed.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<RequestMetricsMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler("/error");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.MapStaticAssets().AllowAnonymous();
app.UseCors("Default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<RetroHub>("/hubs/retrospectives").RequireRateLimiting(RateLimitPolicies.HubConnections);
app.MapHealthChecks("/health").AllowAnonymous();
app.MapGet("/metrics", (HttpContext context, RetroMetrics metrics) =>
{
    var metricsApiKey = builder.Configuration["Metrics:ApiKey"];
    if (!MetricsEndpointAuthorization.IsEndpointEnabled(metricsApiKey, app.Environment.EnvironmentName))
    {
        return Results.NotFound();
    }

    if (!string.IsNullOrWhiteSpace(metricsApiKey) &&
        !MetricsEndpointAuthorization.HasValidApiKey(context.Request, metricsApiKey))
    {
        return Results.Unauthorized();
    }

    return Results.Text(metrics.RenderPrometheus(), "text/plain; version=0.0.4; charset=utf-8");
}).AllowAnonymous();
app.MapGet("/error", () => Results.StatusCode(StatusCodes.Status500InternalServerError)).AllowAnonymous();

app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api") ||
        context.Request.Path.StartsWithSegments("/hubs") ||
        Path.HasExtension(context.Request.Path))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    var indexPath = Path.Combine(webRoot, "index.html");
    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
    context.Response.Headers.Pragma = "no-cache";
    context.Response.Headers.Expires = "0";
    await context.Response.SendFileAsync(indexPath);
}).AllowAnonymous();

app.Run();

public partial class Program { }
