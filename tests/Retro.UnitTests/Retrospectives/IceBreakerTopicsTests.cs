using NUnit.Framework;
using Retro.Application.Retrospectives.Topics;

namespace Retro.UnitTests.Retrospectives;

public class IceBreakerTopicsTests
{
    [Test]
    public void All_ContainsReviewedUniqueTopics()
    {
        Assert.That(IceBreakerTopics.All, Has.Count.EqualTo(931));
        Assert.That(IceBreakerTopics.All.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(931));
        Assert.That(IceBreakerTopics.All, Has.All.Not.Empty);
    }

    [Test]
    public void All_AvoidsQuestionsAboutIndividualAbilityOrPersonality()
    {
        var sensitiveTerms = new[]
        {
            "teammate",
            "weakness",
            "good at",
            "bad at",
            "personality",
            "ability",
            "who ",
            "who's"
        };
        var flagged = IceBreakerTopics.All
            .Where(topic => sensitiveTerms.Any(term => topic.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.That(flagged, Is.Empty);
    }

    [Test]
    public void RandomIndexes_AreInRangeAndNextTopicDiffers()
    {
        var first = IceBreakerTopics.RandomIndex();
        var second = IceBreakerTopics.RandomIndex();

        Assert.That(first, Is.InRange(0, IceBreakerTopics.Count - 1));
        Assert.That(second, Is.InRange(0, IceBreakerTopics.Count - 1));
        Assert.That(
            IceBreakerTopics.NextRandomIndex(first),
            Is.Not.EqualTo(first));
    }
}
