using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Retro.Application.Common;
using Retro.Application.Identity.Dtos;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Mappings;
using Retro.Application.Observability.Interfaces;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Identity.Services;

public sealed class AuthService(
    IRetroDbContext db,
    IGoogleTokenValidator googleTokenValidator,
    IJwtTokenService jwtTokenService,
    ILogger<AuthService> logger,
    IRetroMetrics metrics) : IAuthService
{
    private const string GoogleProvider = "Google";

    public async Task<Result<AuthResponse>> GoogleSignInAsync(GoogleSignInRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return Result<AuthResponse>.Failure("A Google ID token is required.");
        }

        var googleResult = await googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (!googleResult.IsSuccess)
        {
            return Result<AuthResponse>.Failure(googleResult.Message, googleResult.Error);
        }

        var googleUser = googleResult.Data!;
        var email = googleUser.Email.Trim();
        var user = await db.Users
            .SingleOrDefaultAsync(u => u.ExternalProvider == GoogleProvider && u.ExternalProviderId == googleUser.Subject, cancellationToken);
        var isNewUser = false;

        if (user is null)
        {
            user = await db.Users
                .SingleOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), cancellationToken);
            if (user is null)
            {
                user = new User(email, googleUser.Name, googleUser.PictureUrl, GoogleProvider, googleUser.Subject);
                await db.Users.AddAsync(user, cancellationToken);
                isNewUser = true;
            }
            else
            {
                user.LinkExternalProvider(GoogleProvider, googleUser.Subject);
                user.UpdateProfile(googleUser.Name, googleUser.PictureUrl);
            }
        }
        else
        {
            user.UpdateProfile(googleUser.Name, googleUser.PictureUrl);
        }

        await EnsurePersonalWorkspaceAsync(user, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.AuthSignedIn(GoogleProvider, isNewUser);
        logger.LogInformation("User {UserId} signed in with {Provider} (new user: {IsNewUser})", user.Id, GoogleProvider, isNewUser);

        var token = jwtTokenService.CreateUserToken(user.Id, user.Email, user.DisplayName);
        return Result<AuthResponse>.Success(new AuthResponse
        {
            Token = token,
            User = user.ToProfileDto()
        });
    }

    public async Task<Result<AuthResponse>> DevSignInAsync(DevSignInRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Result<AuthResponse>.Failure("Email and display name are required.");
        }

        var email = request.Email.Trim();
        var user = await db.Users
            .SingleOrDefaultAsync(u => u.ExternalProvider == "Dev" && u.ExternalProviderId == email.ToLower(), cancellationToken);
        var isNewUser = false;
        if (user is null)
        {
            user = new User(email, request.DisplayName, null, "Dev", email.ToLower());
            await db.Users.AddAsync(user, cancellationToken);
            isNewUser = true;
        }

        await EnsurePersonalWorkspaceAsync(user, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.AuthSignedIn("Dev", isNewUser);
        logger.LogInformation("User {UserId} signed in with {Provider} (new user: {IsNewUser})", user.Id, "Dev", isNewUser);

        var token = jwtTokenService.CreateUserToken(user.Id, user.Email, user.DisplayName);
        return Result<AuthResponse>.Success(new AuthResponse
        {
            Token = token,
            User = user.ToProfileDto()
        });
    }

    public async Task<Result<UserProfileDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null
            ? Result<UserProfileDto>.Failure("User not found.", ResultError.NotFound)
            : Result<UserProfileDto>.Success(user.ToProfileDto());
    }

    private async Task EnsurePersonalWorkspaceAsync(User user, CancellationToken cancellationToken)
    {
        var ownsWorkspace = await db.Workspaces.AnyAsync(w => w.OwnerUserId == user.Id, cancellationToken);
        if (ownsWorkspace)
        {
            return;
        }

        var workspace = new Workspace($"{user.DisplayName}'s Workspace", user.Id);
        var membership = new WorkspaceMember(workspace.Id, user.Id, WorkspaceRole.Owner);
        await db.Workspaces.AddAsync(workspace, cancellationToken);
        await db.WorkspaceMembers.AddAsync(membership, cancellationToken);
    }
}
