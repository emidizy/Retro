using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Services;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Retrospectives.Services;

public class RetrospectiveAccessPolicyTests
{
    [Test]
    public async Task GetAccessible_Participant_ReturnsParticipantContext()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: true);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var result = await policy.GetAccessibleAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.ParticipantId, Is.EqualTo(guest.Id));
        Assert.That(result.Data.IsParticipantAnonymous, Is.True);
        Assert.That(result.Data.IsFacilitator, Is.False);
        Assert.That(result.Data.WorkspaceId, Is.EqualTo(seeded.Workspace.Id));
    }

    [Test]
    public async Task GetAccessible_WorkspaceMemberWithoutParticipantToken_IsAllowed()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var result = await policy.GetAccessibleAsync(new CallerContext(member.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.ParticipantId, Is.Null);
        Assert.That(result.Data.IsFacilitator, Is.False);
    }

    [Test]
    public async Task GetAccessible_FacilitatorWithoutParticipantToken_IsDetectedByUserId()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var result = await policy.GetAccessibleAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.IsFacilitator, Is.True);
        Assert.That(result.Data.CreatedByUserId, Is.EqualTo(seeded.Facilitator.Id));
    }

    [Test]
    public async Task GetAccessible_Outsider_IsForbidden()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var result = await policy.GetAccessibleAsync(new CallerContext(outsider.Id, null, null), seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task GetAccessible_MissingRetrospective_ReturnsNotFound()
    {
        // Arrange
        using var database = new TestDatabase();
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var result = await policy.GetAccessibleAsync(
            new CallerContext(Guid.NewGuid(), null, null),
            Guid.NewGuid());

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task RequireParticipant_RequiresMatchingParticipantToken()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var noParticipantToken = await policy.RequireParticipantAsync(
            new CallerContext(seeded.Facilitator.Id, null, null),
            seeded.Retrospective.Id);
        var wrongRetrospective = await policy.RequireParticipantAsync(
            new CallerContext(guest.UserId, guest.Id, Guid.NewGuid()),
            seeded.Retrospective.Id);
        var success = await policy.RequireParticipantAsync(TestData.AsParticipant(seeded, guest), seeded.Retrospective.Id);

        // Assert
        Assert.That(noParticipantToken.IsSuccess, Is.False);
        Assert.That(noParticipantToken.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(wrongRetrospective.IsSuccess, Is.False);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.ParticipantId, Is.EqualTo(guest.Id));
    }

    [Test]
    public async Task RequireFacilitator_AllowsOnlyFacilitator()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var guest = await TestData.AddParticipantAsync(database, seeded, "Guest", isAnonymous: false);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var allowed = await policy.RequireFacilitatorAsync(
            TestData.AsParticipant(seeded, seeded.FacilitatorParticipant),
            seeded.Retrospective.Id);
        var denied = await policy.RequireFacilitatorAsync(
            TestData.AsParticipant(seeded, guest),
            seeded.Retrospective.Id);

        // Assert
        Assert.That(allowed.IsSuccess, Is.True);
        Assert.That(allowed.Data!.IsFacilitator, Is.True);
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task IsWorkspaceMember_ReflectsMembership()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var policy = new RetrospectiveAccessPolicy(database.Context);

        // Act
        var facilitatorIsMember = await policy.IsWorkspaceMemberAsync(seeded.Facilitator.Id, seeded.Workspace.Id);
        var memberIsMember = await policy.IsWorkspaceMemberAsync(member.Id, seeded.Workspace.Id);
        var outsiderIsMember = await policy.IsWorkspaceMemberAsync(outsider.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(facilitatorIsMember, Is.True);
        Assert.That(memberIsMember, Is.True);
        Assert.That(outsiderIsMember, Is.False);
    }
}
