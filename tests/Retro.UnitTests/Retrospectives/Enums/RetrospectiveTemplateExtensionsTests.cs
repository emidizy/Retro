using NUnit.Framework;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Retrospectives.Enums;

public class RetrospectiveTemplateExtensionsTests
{
    [Test]
    public void GetDefaultColumnTitles_ReturnsTemplateSpecificTitles()
    {
        // Arrange
        var classic = RetrospectiveTemplate.Classic.GetDefaultColumnTitles();
        var startStopContinue = RetrospectiveTemplate.StartStopContinue.GetDefaultColumnTitles();
        var fourLs = RetrospectiveTemplate.FourLs.GetDefaultColumnTitles();

        // Assert
        Assert.That(classic, Is.EqualTo(new[]
        {
            "What went well",
            "What didn't go well",
            "Ideas for improvement"
        }));
        Assert.That(startStopContinue, Is.EqualTo(new[]
        {
            "Start",
            "Stop",
            "Continue"
        }));
        Assert.That(fourLs, Is.EqualTo(new[]
        {
            "Liked",
            "Learned",
            "Lacked",
            "Longed for"
        }));
    }

    [Test]
    public void GetDefaultColumnTitles_AreUniqueAndNonEmptyForEveryTemplate()
    {
        // Arrange
        var templates = Enum.GetValues<RetrospectiveTemplate>();

        // Act
        var titles = templates.Select(template => template.GetDefaultColumnTitles()).ToList();

        // Assert
        Assert.That(titles, Has.All.Not.Empty);
        Assert.That(titles, Has.All.Matches<string[]>(list => list.Distinct(StringComparer.OrdinalIgnoreCase).Count() == list.Length));
    }
}
