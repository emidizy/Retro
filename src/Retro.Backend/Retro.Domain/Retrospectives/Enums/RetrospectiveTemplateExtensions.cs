using Retro.Domain.Feedback.Enums;

namespace Retro.Domain.Retrospectives.Enums;

public static class RetrospectiveTemplateExtensions
{
    private static readonly FeedbackCategory[] ClassicCategories =
    [
        FeedbackCategory.WentWell,
        FeedbackCategory.DidNotGoWell,
        FeedbackCategory.Improvement
    ];

    private static readonly FeedbackCategory[] StartStopContinueCategories =
    [
        FeedbackCategory.Start,
        FeedbackCategory.Stop,
        FeedbackCategory.Continue
    ];

    private static readonly FeedbackCategory[] FourLsCategories =
    [
        FeedbackCategory.Liked,
        FeedbackCategory.Learned,
        FeedbackCategory.Lacked,
        FeedbackCategory.LongedFor
    ];

    public static IReadOnlyList<FeedbackCategory> GetFeedbackCategories(this RetrospectiveTemplate template)
        => template switch
        {
            RetrospectiveTemplate.Classic => ClassicCategories,
            RetrospectiveTemplate.StartStopContinue => StartStopContinueCategories,
            RetrospectiveTemplate.FourLs => FourLsCategories,
            _ => ClassicCategories
        };

    public static bool SupportsCategory(this RetrospectiveTemplate template, FeedbackCategory category)
        => template.GetFeedbackCategories().Contains(category);
}
