using NUnit.Framework;
using Retro.Domain.Identity.Entities;

namespace Retro.UnitTests.Identity.Entities;

public class UserTests
{
    [Test]
    public void Constructor_GeneratesUniquePublicReference()
    {
        // Arrange
        // Act
        var first = new User("first@test.local", "First", null, "Dev", "first@test.local");
        var second = new User("second@test.local", "Second", null, "Dev", "second@test.local");

        // Assert
        Assert.That(first.Reference, Does.StartWith("usr_"));
        Assert.That(first.Reference, Has.Length.EqualTo(36));
        Assert.That(first.Reference, Is.EqualTo(first.Reference.ToLowerInvariant()));
        Assert.That(first.Reference, Is.Not.EqualTo(second.Reference));
    }
}
