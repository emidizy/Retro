using Retro.Application.Identity.Interfaces;

namespace Retro.WebApi.Automation;

public sealed class AccountRetentionWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AccountRetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var retentionService = scope.ServiceProvider.GetRequiredService<IAccountRetentionService>();
                var result = await retentionService.PurgeExpiredAccountsAsync(stoppingToken);
                if (result.IsSuccess && result.Data > 0)
                {
                    logger.LogInformation("Purged {Count} expired closed account(s).", result.Data);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Closed account retention cleanup failed.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
