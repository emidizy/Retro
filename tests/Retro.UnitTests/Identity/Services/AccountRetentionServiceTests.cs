using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Identity.Options;
using Retro.Application.Identity.Services;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Identity.Services;

public class AccountRetentionServiceTests
{
    [Test]
    public async Task PurgeExpiredAccounts_DeletesOwnedWorkspacesAndClosedUser()
    {
        // Arrange
        using var database = new TestDatabase();
        var db = database.Context;
        var user = new User("closed@test.local", "Closed User", null, "Dev", "closed@test.local");
        var workspace = new Workspace("Closed Workspace", user.Id);
        var membership = new WorkspaceMember(workspace.Id, user.Id, WorkspaceRole.Owner);
        await db.Users.AddAsync(user);
        await db.Workspaces.AddAsync(workspace);
        await db.WorkspaceMembers.AddAsync(membership);
        await db.SaveChangesAsync();
        user.CloseAccount();
        db.Entry(user).Property(entity => entity.ClosedAt).CurrentValue = DateTime.UtcNow.AddDays(-91);
        await db.SaveChangesAsync();
        var service = new AccountRetentionService(
            db,
            Options.Create(new AccountRetentionOptions()),
            NullLogger<AccountRetentionService>.Instance);

        // Act
        var result = await service.PurgeExpiredAccountsAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Is.EqualTo(1));
        Assert.That(await db.Users.CountAsync(), Is.EqualTo(0));
        Assert.That(await db.Workspaces.CountAsync(), Is.EqualTo(0));
        Assert.That(await db.WorkspaceMembers.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task PurgeExpiredAccounts_KeepsAccountsInsideRetentionWindow()
    {
        // Arrange
        using var database = new TestDatabase();
        var db = database.Context;
        var user = new User("recent@test.local", "Recent User", null, "Dev", "recent@test.local");
        await db.Users.AddAsync(user);
        await db.SaveChangesAsync();
        user.CloseAccount();
        db.Entry(user).Property(entity => entity.ClosedAt).CurrentValue = DateTime.UtcNow.AddDays(-89);
        await db.SaveChangesAsync();
        var service = new AccountRetentionService(
            db,
            Options.Create(new AccountRetentionOptions()),
            NullLogger<AccountRetentionService>.Instance);

        // Act
        var result = await service.PurgeExpiredAccountsAsync();

        // Assert
        Assert.That(result.Data, Is.EqualTo(0));
        Assert.That(await db.Users.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task PurgeExpiredAccounts_UsesConfiguredRetentionWindow()
    {
        // Arrange
        using var database = new TestDatabase();
        var db = database.Context;
        var user = new User("custom@test.local", "Custom User", null, "Dev", "custom@test.local");
        await db.Users.AddAsync(user);
        await db.SaveChangesAsync();
        user.CloseAccount();
        db.Entry(user).Property(entity => entity.ClosedAt).CurrentValue = DateTime.UtcNow.AddDays(-31);
        await db.SaveChangesAsync();
        var service = new AccountRetentionService(
            db,
            Options.Create(new AccountRetentionOptions { ClosedAccountRetentionDays = 30 }),
            NullLogger<AccountRetentionService>.Instance);

        // Act
        var result = await service.PurgeExpiredAccountsAsync();

        // Assert
        Assert.That(result.Data, Is.EqualTo(1));
        Assert.That(await db.Users.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task PurgeExpiredAccounts_ReassignsCreatedRetrospectivesAndAnonymizesParticipants()
    {
        // Arrange
        using var database = new TestDatabase();
        var db = database.Context;
        var owner = new User("owner@test.local", "Owner", null, "Dev", "owner@test.local");
        var closed = new User("member@test.local", "Closed Member", null, "Dev", "member@test.local");
        var workspace = new Workspace("Shared Workspace", owner.Id);
        var ownerMembership = new WorkspaceMember(workspace.Id, owner.Id, WorkspaceRole.Owner);
        var memberMembership = new WorkspaceMember(workspace.Id, closed.Id, WorkspaceRole.Member);
        var team = new Team(workspace.Id, "Shared Team");
        var retrospective = new Retrospective(team.Id, "Member Session", RetrospectiveTemplate.Classic, closed.Id);
        var participant = new RetrospectiveParticipant(retrospective.Id, closed.Id, "Closed Member", false);
        await db.Users.AddRangeAsync(owner, closed);
        await db.Workspaces.AddAsync(workspace);
        await db.WorkspaceMembers.AddRangeAsync(ownerMembership, memberMembership);
        await db.Teams.AddAsync(team);
        await db.Retrospectives.AddAsync(retrospective);
        await db.Participants.AddAsync(participant);
        await db.SaveChangesAsync();
        closed.CloseAccount();
        db.Entry(closed).Property(entity => entity.ClosedAt).CurrentValue = DateTime.UtcNow.AddDays(-91);
        await db.SaveChangesAsync();
        var service = new AccountRetentionService(
            db,
            Options.Create(new AccountRetentionOptions()),
            NullLogger<AccountRetentionService>.Instance);

        // Act
        var result = await service.PurgeExpiredAccountsAsync();

        // Assert
        Assert.That(result.Data, Is.EqualTo(1));
        Assert.That(await db.Users.AnyAsync(user => user.Id == closed.Id), Is.False);
        Assert.That(await db.Workspaces.AnyAsync(item => item.Id == workspace.Id), Is.True);
        Assert.That(await db.WorkspaceMembers.AnyAsync(item => item.UserId == closed.Id), Is.False);
        var storedRetrospective = await db.Retrospectives.SingleAsync();
        Assert.That(storedRetrospective.CreatedByUserId, Is.EqualTo(owner.Id));
        var storedParticipant = await db.Participants.SingleAsync();
        Assert.That(storedParticipant.UserId, Is.Null);
        Assert.That(storedParticipant.DisplayName, Is.EqualTo("Anonymous"));
        Assert.That(storedParticipant.IsAnonymous, Is.True);
    }
}
