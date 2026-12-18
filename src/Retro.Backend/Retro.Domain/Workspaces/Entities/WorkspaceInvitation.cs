using System.Text.Json;
using Retro.Domain.Common;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Domain.Workspaces.Entities;

public sealed class WorkspaceInvitation : BaseEntity
{
    private WorkspaceInvitation()
    {
    }

    public WorkspaceInvitation(
        Guid workspaceId,
        string email,
        WorkspaceRole role,
        TeamAccessScope teamAccessScope,
        IEnumerable<Guid> teamIds,
        Guid invitedByUserId,
        string tokenHash,
        DateTime expiresAt,
        bool emailSent)
    {
        WorkspaceId = workspaceId;
        Email = email.Trim().ToLowerInvariant();
        Role = role;
        TeamAccessScope = teamAccessScope;
        TeamIdsJson = JsonSerializer.Serialize(teamIds.Distinct().ToList());
        InvitedByUserId = invitedByUserId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        EmailSent = emailSent;
    }

    public Guid WorkspaceId { get; private set; }

    public string Email { get; private set; } = null!;

    public WorkspaceRole Role { get; private set; }

    public TeamAccessScope TeamAccessScope { get; private set; }

    public string TeamIdsJson { get; private set; } = "[]";

    public Guid InvitedByUserId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTime ExpiresAt { get; private set; }

    public bool EmailSent { get; private set; }

    public DateTime? AcceptedAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public User InvitedByUser { get; private set; } = null!;

    public IReadOnlyList<Guid> GetTeamIds()
    {
        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(TeamIdsJson) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Revoke()
    {
        RevokedAt = DateTime.UtcNow;
        Touch();
    }

    public void MarkAccepted()
    {
        AcceptedAt = DateTime.UtcNow;
        Touch();
    }
}
