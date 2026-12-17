using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Models;

public sealed record RetrospectiveAccessContext(
    Guid RetrospectiveId,
    Guid TeamId,
    Guid WorkspaceId,
    Guid CreatedByUserId,
    RetrospectiveStatus Status,
    RetrospectiveTemplate TemplateType,
    bool IsFeedbackLocked,
    int VotesPerParticipant,
    Guid? ParticipantId,
    bool IsParticipantAnonymous,
    bool IsFacilitator);
