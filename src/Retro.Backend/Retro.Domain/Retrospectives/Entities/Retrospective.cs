using Retro.Domain.ActionItems.Entities;
using Retro.Domain.Common;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Teams.Entities;

namespace Retro.Domain.Retrospectives.Entities;

public sealed class Retrospective : BaseEntity
{
    private Retrospective()
    {
    }

    public Retrospective(Guid teamId, string title, RetrospectiveTemplate templateType, Guid createdByUserId)
    {
        TeamId = teamId;
        Title = title.Trim();
        TemplateType = templateType;
        CreatedByUserId = createdByUserId;
        Status = RetrospectiveStatus.Draft;
        VotesPerParticipant = 3;
    }

    public Guid TeamId { get; private set; }

    public string Title { get; private set; } = null!;

    public RetrospectiveTemplate TemplateType { get; private set; }

    public RetrospectiveStatus Status { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTime? StartsAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public int VotesPerParticipant { get; private set; }

    public bool IsFeedbackLocked { get; private set; }

    public bool IsReviewModeActive { get; private set; }

    public ReviewFilterType ReviewFilter { get; private set; } = ReviewFilterType.All;

    public Guid? ReviewFilterParticipantId { get; private set; }

    public Guid? ReviewSpeakerParticipantId { get; private set; }

    public bool IsFocusModeActive { get; private set; }

    public string? FocusEntryKey { get; private set; }

    public string? InvitationTokenHash { get; private set; }

    public DateTime? InvitationTokenExpiresAt { get; private set; }

    public DateTime? InvitationRevokedAt { get; private set; }

    public Team Team { get; private set; } = null!;

    public User CreatedBy { get; private set; } = null!;

    public ICollection<RetrospectiveParticipant> Participants { get; private set; } = new List<RetrospectiveParticipant>();

    public ICollection<RetrospectiveColumn> Columns { get; private set; } = new List<RetrospectiveColumn>();

    public ICollection<FeedbackItem> FeedbackItems { get; private set; } = new List<FeedbackItem>();

    public ICollection<FeedbackGroup> FeedbackGroups { get; private set; } = new List<FeedbackGroup>();

    public ICollection<ActionItem> ActionItems { get; private set; } = new List<ActionItem>();

    public bool IsCompleted => Status == RetrospectiveStatus.Completed;

    public void Rename(string title)
    {
        if (Status != RetrospectiveStatus.Draft)
        {
            throw new InvalidOperationException("Only draft retrospectives can be edited.");
        }

        Title = title.Trim();
        Touch();
    }

    public void ChangeTemplate(RetrospectiveTemplate template)
    {
        if (Status != RetrospectiveStatus.Draft)
        {
            throw new InvalidOperationException("Only draft retrospectives can change template.");
        }

        TemplateType = template;
        Touch();
    }

    public void SetVotesPerParticipant(int votes)
    {
        if (votes is < 1 or > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(votes), "Votes per participant must be between 1 and 50.");
        }

        VotesPerParticipant = votes;
        Touch();
    }

    public void Start()
    {
        if (Status != RetrospectiveStatus.Draft)
        {
            throw new InvalidOperationException("Only draft retrospectives can be started.");
        }

        Status = RetrospectiveStatus.Collecting;
        StartsAt = DateTime.UtcNow;
        Touch();
    }

    public void MoveToDiscussion()
    {
        if (Status != RetrospectiveStatus.Collecting)
        {
            throw new InvalidOperationException("Only collecting retrospectives can move to discussion.");
        }

        Status = RetrospectiveStatus.Discussing;
        Touch();
    }

    public void Complete()
    {
        if (Status != RetrospectiveStatus.Discussing)
        {
            throw new InvalidOperationException("Only discussing retrospectives can be completed.");
        }

        Status = RetrospectiveStatus.Completed;
        IsFeedbackLocked = true;
        CompletedAt = DateTime.UtcNow;
        ResetReviewState();
        Touch();
    }

    private void ResetReviewState()
    {
        IsReviewModeActive = false;
        ReviewFilter = ReviewFilterType.All;
        ReviewFilterParticipantId = null;
        ReviewSpeakerParticipantId = null;
        IsFocusModeActive = false;
        FocusEntryKey = null;
    }

    public void SetFeedbackLocked(bool locked)
    {
        if (Status == RetrospectiveStatus.Completed)
        {
            throw new InvalidOperationException("Completed retrospectives are read-only.");
        }

        IsFeedbackLocked = locked;
        Touch();
    }

    public void SetReviewState(
        bool active,
        ReviewFilterType filter,
        Guid? filterParticipantId,
        Guid? speakerParticipantId,
        bool focusActive,
        string? focusEntryKey)
    {
        if (Status != RetrospectiveStatus.Discussing)
        {
            throw new InvalidOperationException("Review mode is only available during discussion.");
        }

        if (!active)
        {
            ResetReviewState();
            Touch();
            return;
        }

        if (!Enum.IsDefined(filter))
        {
            throw new ArgumentException("Unknown review filter.", nameof(filter));
        }

        if (filter == ReviewFilterType.Participant && !filterParticipantId.HasValue)
        {
            throw new ArgumentException("A participant is required for the participant filter.", nameof(filterParticipantId));
        }

        if (focusActive && string.IsNullOrWhiteSpace(focusEntryKey))
        {
            throw new ArgumentException("A focus entry key is required when focus mode is active.", nameof(focusEntryKey));
        }

        if (focusEntryKey is { Length: > 100 })
        {
            throw new ArgumentException("The focus entry key cannot exceed 100 characters.", nameof(focusEntryKey));
        }

        IsReviewModeActive = true;
        ReviewFilter = filter;
        ReviewFilterParticipantId = filter == ReviewFilterType.Participant ? filterParticipantId : null;
        ReviewSpeakerParticipantId = speakerParticipantId;
        IsFocusModeActive = focusActive;
        FocusEntryKey = focusActive ? focusEntryKey!.Trim() : null;
        Touch();
    }

    public void SetInvitation(string tokenHash, DateTime expiresAt)
    {
        InvitationTokenHash = tokenHash;
        InvitationTokenExpiresAt = expiresAt;
        InvitationRevokedAt = null;
        Touch();
    }

    public void RevokeInvitation()
    {
        InvitationTokenHash = null;
        InvitationTokenExpiresAt = null;
        InvitationRevokedAt = DateTime.UtcNow;
        Touch();
    }
}
