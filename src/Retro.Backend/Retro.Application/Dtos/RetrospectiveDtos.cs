using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

public class RetrospectiveDto
{
    public Guid Id { get; init; }

    public Guid TeamId { get; init; }

    public required string TeamName { get; init; }

    public Guid WorkspaceId { get; init; }

    public required string WorkspaceName { get; init; }

    public required string Title { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; }

    public RetrospectiveStatus Status { get; init; }

    public Guid CreatedByUserId { get; init; }

    public required string FacilitatorDisplayName { get; init; }

    public DateTime? StartsAt { get; init; }

    public DateTime? CompletedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public int VotesPerParticipant { get; init; }

    public bool IsFeedbackLocked { get; init; }

    public int ParticipantCount { get; init; }

    public int FeedbackCount { get; init; }

    public DateTime? InvitationExpiresAt { get; init; }

    public bool InvitationIsActive { get; init; }
}

public sealed class RetrospectiveDetailDto : RetrospectiveDto
{
    public IReadOnlyList<ParticipantDto> Participants { get; init; } = [];

    public IReadOnlyList<FeedbackDto> Feedback { get; init; } = [];

    public IReadOnlyList<FeedbackGroupDto> Groups { get; init; } = [];

    public IReadOnlyList<ActionItemDto> ActionItems { get; init; } = [];

    public bool IsFacilitator { get; init; }

    public Guid? CurrentParticipantId { get; init; }

    public int VotesUsed { get; init; }

    public int VotesRemaining { get; init; }
}

public sealed class CreateRetrospectiveRequest
{
    public required string Title { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; } = RetrospectiveTemplate.Classic;
}

public sealed class UpdateRetrospectiveRequest
{
    public string? Title { get; init; }

    public RetrospectiveTemplate? TemplateType { get; init; }

    public int? VotesPerParticipant { get; init; }
}

public sealed class ParticipantDto
{
    public Guid Id { get; init; }

    public required string DisplayName { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsFacilitator { get; init; }

    public bool IsCurrentParticipant { get; init; }

    public DateTime JoinedAt { get; init; }

    public DateTime LastSeenAt { get; init; }
}

public sealed class JoinRetrospectiveRequest
{
    public string? DisplayName { get; init; }

    public bool IsAnonymous { get; init; }
}

public sealed class JoinRetrospectiveResponse
{
    public required string Token { get; init; }

    public Guid ParticipantId { get; init; }

    public Guid RetrospectiveId { get; init; }

    public required string DisplayName { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsFacilitator { get; init; }
}

public sealed class InvitationResponse
{
    public required string Token { get; init; }

    public DateTime ExpiresAt { get; init; }
}

public sealed class LockFeedbackRequest
{
    public bool Locked { get; init; } = true;
}
