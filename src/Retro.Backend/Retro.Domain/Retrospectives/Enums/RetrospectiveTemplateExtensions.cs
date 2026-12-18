namespace Retro.Domain.Retrospectives.Enums;

public static class RetrospectiveTemplateExtensions
{
    private static readonly string[] ClassicColumns =
    [
        "What went well",
        "What didn't go well",
        "Ideas for improvement"
    ];

    private static readonly string[] StartStopContinueColumns =
    [
        "Start",
        "Stop",
        "Continue"
    ];

    private static readonly string[] FourLsColumns =
    [
        "Liked",
        "Learned",
        "Lacked",
        "Longed for"
    ];

    public static IReadOnlyList<string> GetDefaultColumnTitles(this RetrospectiveTemplate template)
        => template switch
        {
            RetrospectiveTemplate.Classic => ClassicColumns,
            RetrospectiveTemplate.StartStopContinue => StartStopContinueColumns,
            RetrospectiveTemplate.FourLs => FourLsColumns,
            _ => ClassicColumns
        };
}
