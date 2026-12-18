using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Common;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Options;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Options;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Outbox.Options;
using Retro.Infrastructure.Authentication;
using Retro.Infrastructure.Notifications;
using Retro.Infrastructure.Observability.Services;
using Retro.Infrastructure.Persistence;

namespace Retro.Infrastructure.Extensions;

public static class ServiceRegistry
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<GoogleAuthOptions>(configuration.GetSection(GoogleAuthOptions.SectionName));
        services.Configure<AccountRetentionOptions>(configuration.GetSection(AccountRetentionOptions.SectionName));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<BrevoOptions>(configuration.GetSection(BrevoOptions.SectionName));
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<RetroDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
        services.AddScoped<IRetroDbContext>(provider => provider.GetRequiredService<RetroDbContext>());
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<RetroMetrics>();
        services.AddSingleton<IRetroMetrics>(provider => provider.GetRequiredService<RetroMetrics>());

        if (!string.IsNullOrWhiteSpace(configuration["Brevo:ApiKey"]))
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>();
        }

        return services;
    }
}
