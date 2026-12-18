using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Identity.Dtos;
using Retro.Application.Identity.Models;
using Retro.Application.Identity.Services;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Identity.Services;

public class AuthServiceTests
{
    [Test]
    public async Task GoogleSignIn_RejectsMissingToken()
    {
        // Arrange
        using var database = new TestDatabase();
        var validator = new StubGoogleTokenValidator();
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = string.Empty });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(validator.Calls, Is.EqualTo(0));
    }

    [Test]
    public async Task GoogleSignIn_PropagatesValidatorFailure()
    {
        // Arrange
        using var database = new TestDatabase();
        var validator = new StubGoogleTokenValidator
        {
            NextResult = Result<GoogleUserInfo>.Failure("Invalid Google token.", ResultError.Unauthorized)
        };
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = "token" });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Unauthorized));
        Assert.That(validator.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task GoogleSignIn_NewUser_CreatesUserWorkspaceAndMembership()
    {
        // Arrange
        using var database = new TestDatabase();
        var validator = new StubGoogleTokenValidator
        {
            NextResult = Result<GoogleUserInfo>.Success(
                new GoogleUserInfo("google-sub", "alice@test.local", "Alice", "https://picture.test/alice.png"))
        };
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = "token" });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var user = await database.Context.Users.SingleAsync();
        Assert.That(result.Data!.Token, Is.EqualTo($"user-token:{user.Id}"));
        Assert.That(result.Data.ExpiresAt, Is.GreaterThan(DateTimeOffset.UtcNow));
        Assert.That(result.Data.User.Email, Is.EqualTo("alice@test.local"));
        Assert.That(user.ExternalProvider, Is.EqualTo("Google"));
        Assert.That(user.ExternalProviderId, Is.EqualTo("google-sub"));
        Assert.That(await database.Context.Workspaces.AnyAsync(w => w.OwnerUserId == user.Id), Is.True);
        Assert.That(
            await database.Context.WorkspaceMembers.AnyAsync(m => m.UserId == user.Id && m.Role == WorkspaceRole.Owner),
            Is.True);
    }

    [Test]
    public async Task GoogleSignIn_ExistingEmail_LinksProviderAndUpdatesProfile()
    {
        // Arrange
        using var database = new TestDatabase();
        var existing = new User("alice@test.local", "Old Name", null, "Dev", "alice@test.local");
        await database.Context.Users.AddAsync(existing);
        await database.Context.SaveChangesAsync();
        var validator = new StubGoogleTokenValidator
        {
            NextResult = Result<GoogleUserInfo>.Success(
                new GoogleUserInfo("google-sub", "alice@test.local", "New Name", "https://picture.test/new.png"))
        };
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = "token" });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var user = await database.Context.Users.SingleAsync();
        Assert.That(user.Id, Is.EqualTo(existing.Id));
        Assert.That(user.ExternalProvider, Is.EqualTo("Google"));
        Assert.That(user.ExternalProviderId, Is.EqualTo("google-sub"));
        Assert.That(user.DisplayName, Is.EqualTo("New Name"));
        Assert.That(user.ProfileImageUrl, Is.EqualTo("https://picture.test/new.png"));
    }

    [Test]
    public async Task GoogleSignIn_ExistingProviderAccount_ReusesUser()
    {
        // Arrange
        using var database = new TestDatabase();
        var existing = new User("alice@test.local", "Alice", null, "Google", "google-sub");
        await database.Context.Users.AddAsync(existing);
        await database.Context.SaveChangesAsync();
        var validator = new StubGoogleTokenValidator
        {
            NextResult = Result<GoogleUserInfo>.Success(
                new GoogleUserInfo("google-sub", "alice@test.local", "Alice Updated", null))
        };
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = "token" });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var user = await database.Context.Users.SingleAsync();
        Assert.That(user.Id, Is.EqualTo(existing.Id));
        Assert.That(user.DisplayName, Is.EqualTo("Alice Updated"));
    }

    [Test]
    public async Task DevSignIn_RejectsMissingEmailOrDisplayName()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new AuthService(database.Context, new StubGoogleTokenValidator(), new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var result = await service.DevSignInAsync(new DevSignInRequest { Email = "", DisplayName = "Dev" });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public async Task DevSignIn_CreatesUserAndPersonalWorkspace_ThenReusesAccount()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new AuthService(database.Context, new StubGoogleTokenValidator(), new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var first = await service.DevSignInAsync(new DevSignInRequest { Email = "dev@test.local", DisplayName = "Dev User" });
        var second = await service.DevSignInAsync(new DevSignInRequest { Email = "dev@test.local", DisplayName = "Dev User" });

        // Assert
        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(await database.Context.Users.CountAsync(), Is.EqualTo(1));
        Assert.That(await database.Context.Workspaces.CountAsync(), Is.EqualTo(1));
        Assert.That(await database.Context.WorkspaceMembers.CountAsync(), Is.EqualTo(1));
        Assert.That(first.Data!.User.Email, Is.EqualTo(second.Data!.User.Email));
    }

    [Test]
    public async Task CloseAccount_SetsClosedAtAndBlocksFutureSignIn()
    {
        // Arrange
        using var database = new TestDatabase();
        var validator = new StubGoogleTokenValidator
        {
            NextResult = Result<GoogleUserInfo>.Success(
                new GoogleUserInfo("google-sub", "close@test.local", "Closed User", null))
        };
        var service = new AuthService(database.Context, validator, new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);
        var signedIn = await service.DevSignInAsync(new DevSignInRequest { Email = "close@test.local", DisplayName = "Closed User" });
        var user = await database.Context.Users.SingleAsync();

        // Act
        var closed = await service.CloseAccountAsync(user.Id);
        var devAgain = await service.DevSignInAsync(new DevSignInRequest { Email = "close@test.local", DisplayName = "Closed User" });
        var googleAgain = await service.GoogleSignInAsync(new GoogleSignInRequest { IdToken = "token" });
        var me = await service.GetMeAsync(user.Id);

        // Assert
        Assert.That(signedIn.IsSuccess, Is.True);
        Assert.That(closed.IsSuccess, Is.True);
        Assert.That((await database.Context.Users.SingleAsync()).ClosedAt, Is.Not.Null);
        Assert.That(devAgain.IsSuccess, Is.False);
        Assert.That(devAgain.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(devAgain.Message, Does.Contain("closed"));
        Assert.That(googleAgain.IsSuccess, Is.False);
        Assert.That(googleAgain.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(me.IsSuccess, Is.False);
    }

    [Test]
    public async Task GetMe_ReturnsProfileOrNotFound()
    {
        // Arrange
        using var database = new TestDatabase();
        var user = await TestData.AddUserAsync(database, "me@test.local", "Me");
        var service = new AuthService(database.Context, new StubGoogleTokenValidator(), new StubJwtTokenService(), NullLogger<AuthService>.Instance, NoopRetroMetrics.Instance);

        // Act
        var found = await service.GetMeAsync(user.Id);
        var missing = await service.GetMeAsync(Guid.NewGuid());

        // Assert
        Assert.That(found.IsSuccess, Is.True);
        Assert.That(found.Data!.DisplayName, Is.EqualTo("Me"));
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
    }
}
