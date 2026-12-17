using NUnit.Framework;
using Retro.Domain.Feedback.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.UnitTests.Retrospectives.Enums;

public class RetrospectiveTemplateExtensionsTests
{
    [Test]
    public void GetFeedbackCategories_ReturnsTemplateSpecificCategories()
    {
        // Arrange
        var classic = RetrospectiveTemplate.Classic.GetFeedbackCategories();
        var startStopContinue = RetrospectiveTemplate.StartStopContinue.GetFeedbackCategories();
        var fourLs = RetrospectiveTemplate.FourLs.GetFeedbackCategories();

        // Act
        var result = new[] { classic, startStopContinue, fourLs };

        // Assert
        Assert.That(classic, Is.EqualTo(new[]
        {
            FeedbackCategory.WentWell,
            FeedbackCategory.DidNotGoWell,
            FeedbackCategory.Improvement
        }));
        Assert.That(startStopContinue, Is.EqualTo(new[]
        {
            FeedbackCategory.Start,
            FeedbackCategory.Stop,
            FeedbackCategory.Continue
        }));
        Assert.That(fourLs, Is.EqualTo(new[]
        {
            FeedbackCategory.Liked,
            FeedbackCategory.Learned,
            FeedbackCategory.Lacked,
            FeedbackCategory.LongedFor
        }));
        Assert.That(result, Has.All.Not.Empty);
    }

    [Test]
    public void SupportsCategory_MatchesOnlyCategoriesOfTheTemplate()
    {
        // Arrange
        // Act
        var classicSupportsStart = RetrospectiveTemplate.Classic.SupportsCategory(FeedbackCategory.Start);
        var startSupportsStart = RetrospectiveTemplate.StartStopContinue.SupportsCategory(FeedbackCategory.Start);
        var fourLsSupportsLongedFor = RetrospectiveTemplate.FourLs.SupportsCategory(FeedbackCategory.LongedFor);
        var fourLsSupportsWentWell = RetrospectiveTemplate.FourLs.SupportsCategory(FeedbackCategory.WentWell);

        // Assert
        Assert.That(classicSupportsStart, Is.False);
        Assert.That(startSupportsStart, Is.True);
        Assert.That(fourLsSupportsLongedFor, Is.True);
        Assert.That(fourLsSupportsWentWell, Is.False);
    }
}
