using Retro.Application.Common;
using Retro.Application.Identity.Models;

namespace Retro.Application.Identity.Interfaces;

public interface IGoogleTokenValidator
{
    Task<Result<GoogleUserInfo>> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}
