using NUnit.Framework;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Retrospectives.Entities;

public class RetrospectiveTests
{
    [Test]
    public void Start_FromDraft_MovesToCollectingAndSetsStart()
    {
        // Arrange
        var retrospective = NewRetrospective();

        // Act
        retrospective.Start();

        // Assert
        Assert.That(retrospective.Status, Is.EqualTo(RetrospectiveStatus.Collecting));
        Assert.That(retrospective.StartsAt, Is.Not.Null);
    }

    [Test]
    public void FullLifecycle_MovesThroughEveryStage()
    {
        // Arrange
        var retrospective = NewRetrospective();

        // Act
        retrospective.Start();
        retrospective.MoveToDiscussion();
        retrospective.Complete();

        // Assert
        Assert.That(retrospective.Status, Is.EqualTo(RetrospectiveStatus.Completed));
        Assert.That(retrospective.CompletedAt, Is.Not.Null);
        Assert.That(retrospective.IsFeedbackLocked, Is.True);
    }

    [Test]
    public void Draft_InvalidTransitions_Throw()
    {
        // Arrange
        var draft = NewRetrospective();

        // Act
        Action moveToDiscussion = () => draft.MoveToDiscussion();
        Action complete = () => draft.Complete();

        // Assert
        Assert.That(moveToDiscussion, Throws.InvalidOperationException);
        Assert.That(complete, Throws.InvalidOperationException);
    }

    [Test]
    public void Collecting_InvalidTransitions_Throw()
    {
        // Arrange
        var collecting = NewRetrospective();
        collecting.Start();

        // Act
        Action start = () => collecting.Start();
        Action complete = () => collecting.Complete();

        // Assert
        Assert.That(start, Throws.InvalidOperationException);
        Assert.That(complete, Throws.InvalidOperationException);
    }

    [Test]
    public void DraftOnly_AllowsEditing()
    {
        // Arrange
        var retrospective = NewRetrospective();

        // Act
        retrospective.Rename("New title");
        retrospective.ChangeTemplate(RetrospectiveTemplate.StartStopContinue);

        // Assert
        Assert.That(retrospective.Title, Is.EqualTo("New title"));
        Assert.That(retrospective.TemplateType, Is.EqualTo(RetrospectiveTemplate.StartStopContinue));
    }

    [Test]
    public void Completed_RejectsEditsAndLockChanges()
    {
        // Arrange
        var retrospective = NewRetrospective();
        retrospective.Start();
        retrospective.MoveToDiscussion();
        retrospective.Complete();

        // Act
        Action rename = () => retrospective.Rename("Nope");
        Action changeTemplate = () => retrospective.ChangeTemplate(RetrospectiveTemplate.FourLs);
        Action lockFeedback = () => retrospective.SetFeedbackLocked(false);

        // Assert
        Assert.That(rename, Throws.InvalidOperationException);
        Assert.That(changeTemplate, Throws.InvalidOperationException);
        Assert.That(lockFeedback, Throws.InvalidOperationException);
    }

    [Test]
    public void Invitation_CanBeSet()
    {
        // Arrange
        var retrospective = NewRetrospective();
        var expires = DateTime.UtcNow.AddDays(7);

        // Act
        retrospective.SetInvitation("hash", expires);

        // Assert
        Assert.That(retrospective.InvitationTokenHash, Is.EqualTo("hash"));
        Assert.That(retrospective.InvitationRevokedAt, Is.Null);
    }

    [Test]
    public void Invitation_CanBeRevoked()
    {
        // Arrange
        var retrospective = NewRetrospective();
        retrospective.SetInvitation("hash", DateTime.UtcNow.AddDays(7));

        // Act
        retrospective.RevokeInvitation();

        // Assert
        Assert.That(retrospective.InvitationTokenHash, Is.Null);
        Assert.That(retrospective.InvitationRevokedAt, Is.Not.Null);
    }

    private static Retrospective NewRetrospective()
        => new(Guid.NewGuid(), "Sprint Retro", RetrospectiveTemplate.Classic, Guid.NewGuid());
}
