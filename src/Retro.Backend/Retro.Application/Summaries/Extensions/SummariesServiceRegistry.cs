using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Summaries.Interfaces;
using Retro.Application.Summaries.Services;

namespace Retro.Application.Summaries.Extensions;

public static class SummariesServiceRegistry
{
    public static IServiceCollection AddSummariesModule(this IServiceCollection services)
    {
        services.AddScoped<ISummaryService, SummaryService>();
        services.AddScoped<ISummaryShareService, SummaryShareService>();
        services.AddScoped<IExportService, ExportService>();
        return services;
    }
}
