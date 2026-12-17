namespace Retro.Domain.Enums;

public enum WorkspacePlan
{
    Free,
    Pro
}

public enum WorkspaceRole
{
    Owner,
    Admin,
    Member
}

public enum RetrospectiveStatus
{
    Draft,
    Collecting,
    Discussing,
    Completed
}

public enum RetrospectiveTemplate
{
    Classic,
    StartStopContinue,
    FourLs
}

public enum FeedbackCategory
{
    WentWell,
    DidNotGoWell,
    Improvement
}

public enum ReactionType
{
    ThumbsUp,
    Heart,
    Eyes,
    PartyPopper
}

public enum ActionItemStatus
{
    Open,
    InProgress,
    Completed
}
