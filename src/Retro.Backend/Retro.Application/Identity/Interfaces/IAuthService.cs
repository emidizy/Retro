using Retro.Application.Common;
using Retro.Application.Identity.Dtos;

namespace Retro.Application.Identity.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponse>> GoogleSignInAsync(GoogleSignInRequest request, CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> DevSignInAsync(DevSignInRequest request, CancellationToken cancellationToken = default);

    Task<Result<UserProfileDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<bool>> CloseAccountAsync(Guid userId, CancellationToken cancellationToken = default);
}
