using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Retrospectives.Dtos;

public class RetrospectiveDto
{
    public Guid Id { get; init; }

    public Guid TeamId { get; init; }

    public required string TeamName { get; init; }

    public Guid WorkspaceId { get; init; }

    public required string WorkspaceName { get; init; }

    public WorkspacePlan WorkspacePlan { get; init; }

    public required string Title { get; init; }

    public RetrospectiveTemplate TemplateType { get; init; }

    public RetrospectiveStatus Status { get; init; }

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
