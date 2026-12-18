using Retro.Application.Common;

namespace Retro.Application.Identity.Interfaces;

public interface IAccountRetentionService
{
    Task<Result<int>> PurgeExpiredAccountsAsync(CancellationToken cancellationToken = default);
}
