using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Retro.Application.ActionItems.Mappings;
using Retro.Application.Common;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Feedback.Mappings;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Mappings;
using Retro.Application.Retrospectives.Topics;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Retrospectives.Services;

public sealed class RetrospectiveService(
    IRetroDbContext db,
    IPlanService planService,
    IRetrospectiveAccessPolicy accessPolicy,
    IJwtTokenService jwtTokenService,
    IRetrospectiveNotifier notifier,
    ITeamNotificationService teamNotificationService,
    ILogger<RetrospectiveService> logger,
    IRetroMetrics metrics) : IRetrospectiveService
{
    private const int InvitationLifetimeDays = 7;
    private const int MaxTitleLength = 300;
    private const int MaxHistoryPageSize = 50;

    public async Task<Result<RetrospectivePageDto>> ListByTeamAsync(
        Guid userId,
        Guid teamId,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        RetrospectiveStatus? status = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return Result<RetrospectivePageDto>.Failure("Page must be at least 1.");
        }

        if (pageSize is < 1 or > MaxHistoryPageSize)
        {
            return Result<RetrospectivePageDto>.Failure($"Page size must be between 1 and {MaxHistoryPageSize}.");
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return Result<RetrospectivePageDto>.Failure("The start date cannot be after the end date.");
        }

        var team = await db.Teams
            .AsNoTracking()
            .Include(t => t.Workspace)
            .SingleOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Result<RetrospectivePageDto>.Failure("Team not found.", ResultError.NotFound);
        }

        if (!await accessPolicy.CanAccessTeamAsync(userId, team.WorkspaceId, teamId, cancellationToken))
        {
            return Result<RetrospectivePageDto>.Failure("Team not found.", ResultError.NotFound);
        }

        var cutoff = await planService.GetHistoryCutoffAsync(team.Workspace.Plan, cancellationToken);
        var query = db.Retrospectives
            .AsNoTracking()
            .Where(r => r.TeamId == teamId);

        if (cutoff.HasValue)
        {
            query = query.Where(r => r.CreatedAt >= cutoff.Value);
        }

        var searchTerm = search?.Trim();
        if (!string.IsNullOrEmpty(searchTerm))
        {
            var lowered = searchTerm.ToLowerInvariant();
            query = query.Where(r => r.Title.ToLower().Contains(lowered));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (from.HasValue)
        {
            var fromUtc = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(r => r.CreatedAt >= fromUtc);
        }

        if (to.HasValue)
        {
            var toExclusive = to.Value == DateOnly.MaxValue
                ? DateTime.MaxValue
                : to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(r => r.CreatedAt < toExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        var skip = (long)(page - 1) * pageSize;
        var retrospectives = skip >= int.MaxValue
            ? []
            : await query
                .Include(r => r.Team)
                .ThenInclude(t => t.Workspace)
                .Include(r => r.CreatedBy)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

        var ids = retrospectives.Select(r => r.Id).ToList();
        var participantCounts = ids.Count == 0
            ? new Dictionary<Guid, int>()
            : await db.Participants
                .AsNoTracking()
                .Where(p => ids.Contains(p.RetrospectiveId))
                .GroupBy(p => p.RetrospectiveId)
                .Select(g => new { RetrospectiveId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RetrospectiveId, x => x.Count, cancellationToken);
        var feedbackCounts = ids.Count == 0
            ? new Dictionary<Guid, int>()
            : await db.FeedbackItems
                .AsNoTracking()
                .Where(f => ids.Contains(f.RetrospectiveId))
                .GroupBy(f => f.RetrospectiveId)
                .Select(g => new { RetrospectiveId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RetrospectiveId, x => x.Count, cancellationToken);

        return Result<RetrospectivePageDto>.Success(new RetrospectivePageDto
        {
            Items = retrospectives
                .Select(r => Map(
                    r,
                    participantCounts.GetValueOrDefault(r.Id),
                    feedbackCounts.GetValueOrDefault(r.Id)))
                .ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    public async Task<Result<RetrospectiveDto>> CreateAsync(
        Guid userId,
        Guid teamId,
        CreateRetrospectiveRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > MaxTitleLength)
        {
            return Result<RetrospectiveDto>.Failure("A title of up to 300 characters is required.");
        }

        var team = await db.Teams
            .AsNoTracking()
            .Include(t => t.Workspace)
            .SingleOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Result<RetrospectiveDto>.Failure("Team not found.", ResultError.NotFound);
        }

        if (!await accessPolicy.CanAccessTeamAsync(userId, team.WorkspaceId, teamId, cancellationToken))
        {
            return Result<RetrospectiveDto>.Failure("Team not found.", ResultError.NotFound);
        }

        var templateCheck = await planService.EnsureTemplateAllowedAsync(team.Workspace.Plan, request.TemplateType, cancellationToken);
        if (!templateCheck.IsSuccess)
        {
            return Result<RetrospectiveDto>.Failure(templateCheck.Message, templateCheck.Error);
        }

        var creator = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
        var retrospective = new Retrospective(teamId, request.Title, request.TemplateType, userId);
        await db.Retrospectives.AddAsync(retrospective, cancellationToken);
        var columns = request.TemplateType
            .GetDefaultColumnTitles()
            .Select((title, index) => new RetrospectiveColumn(retrospective.Id, title, index))
            .ToList();
        await db.RetrospectiveColumns.AddRangeAsync(columns, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.RetrospectiveCreated();

        return Result<RetrospectiveDto>.Success(Map(retrospective, team, team.Workspace, creator, 0, 0));
    }

    public async Task<Result<RetrospectiveDetailDto>> GetAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<RetrospectiveDetailDto>.Failure(accessible.Message, accessible.Error);
        }

        var accessContext = accessible.Data!;
        var retrospective = await db.Retrospectives
            .AsNoTracking()
            .Include(r => r.Team)
            .ThenInclude(t => t.Workspace)
            .Include(r => r.CreatedBy)
            .SingleAsync(r => r.Id == retrospectiveId, cancellationToken);
        var columns = await db.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == retrospectiveId)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellationToken);
        var participants = await db.Participants
            .AsNoTracking()
            .Where(p => p.RetrospectiveId == retrospectiveId)
            .OrderBy(p => p.JoinedAt)
            .ToListAsync(cancellationToken);
        var feedbackItems = await db.FeedbackItems
            .AsNoTracking()
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .Where(f => f.RetrospectiveId == retrospectiveId)
            .OrderBy(f => f.CreatedAt)
            .ToListAsync(cancellationToken);
        var groups = await db.FeedbackGroups
            .AsNoTracking()
            .Include(g => g.FeedbackItems)
            .Where(g => g.RetrospectiveId == retrospectiveId)
            .OrderBy(g => g.CreatedAt)
            .ToListAsync(cancellationToken);
        var actions = await db.ActionItems
            .AsNoTracking()
            .Include(a => a.AssignedToParticipant)
            .Where(a => a.RetrospectiveId == retrospectiveId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var currentParticipantId = accessContext.ParticipantId;
        var votesUsed = currentParticipantId.HasValue
            ? feedbackItems.SelectMany(f => f.Votes).Count(v => v.ParticipantId == currentParticipantId.Value)
            : 0;
        var isFacilitator = accessContext.IsFacilitator;

        var detail = new RetrospectiveDetailDto
        {
            Id = retrospective.Id,
            TeamId = retrospective.TeamId,
            TeamName = retrospective.Team.Name,
            WorkspaceId = retrospective.Team.WorkspaceId,
            WorkspaceName = retrospective.Team.Workspace?.Name ?? string.Empty,
            WorkspacePlan = retrospective.Team.Workspace?.Plan ?? WorkspacePlan.Free,
            Title = retrospective.Title,
            TemplateType = retrospective.TemplateType,
            Status = retrospective.Status,
            FacilitatorDisplayName = retrospective.CreatedBy?.DisplayName ?? string.Empty,
            StartsAt = retrospective.StartsAt,
            CompletedAt = retrospective.CompletedAt,
            CreatedAt = retrospective.CreatedAt,
            UpdatedAt = retrospective.UpdatedAt,
            VotesPerParticipant = retrospective.VotesPerParticipant,
            IsFeedbackLocked = retrospective.IsFeedbackLocked,
            ParticipantCount = participants.Count,
            FeedbackCount = feedbackItems.Count,
            InvitationExpiresAt = retrospective.InvitationTokenExpiresAt,
            InvitationIsActive = IsInvitationActive(retrospective),
            Columns = columns.Select(c => c.ToDto()).ToList(),
            Participants = participants
                .Select(p => p.ToDto(retrospective.CreatedByUserId, currentParticipantId))
                .ToList(),
            Feedback = feedbackItems.Select(f => f.ToDto(currentParticipantId)).ToList(),
            Groups = groups.Select(g => g.ToDto(g.FeedbackItems.Count)).ToList(),
            ActionItems = actions.Select(a => a.ToDto()).ToList(),
            IsFacilitator = isFacilitator,
            CurrentParticipantId = currentParticipantId,
            ReviewState = MapReviewState(retrospective),
            IceBreaker = MapIceBreakerState(retrospective, participants.Select(p => p.Id)),
            VotesUsed = votesUsed,
            VotesRemaining = Math.Max(0, retrospective.VotesPerParticipant - votesUsed)
        };

        return Result<RetrospectiveDetailDto>.Success(detail);
    }

    public async Task<Result<RetrospectiveDto>> UpdateAsync(
        Guid userId,
        Guid retrospectiveId,
        UpdateRetrospectiveRequest request,
        CancellationToken cancellationToken = default)
    {
        var retrospective = await db.Retrospectives
            .Include(r => r.Team)
            .ThenInclude(t => t.Workspace)
            .Include(r => r.CreatedBy)
            .SingleOrDefaultAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<RetrospectiveDto>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        if (retrospective.CreatedByUserId != userId)
        {
            return Result<RetrospectiveDto>.Failure("Only the facilitator can edit this retrospective.", ResultError.Forbidden);
        }

        if (request.Title is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > MaxTitleLength)
            {
                return Result<RetrospectiveDto>.Failure("A title of up to 300 characters is required.");
            }

            try
            {
                retrospective.Rename(request.Title);
            }
            catch (InvalidOperationException ex)
            {
                return Result<RetrospectiveDto>.Failure(ex.Message, ResultError.Conflict);
            }
        }

        if (request.TemplateType.HasValue)
        {
            if (retrospective.Status != RetrospectiveStatus.Draft)
            {
                return Result<RetrospectiveDto>.Failure("Only draft retrospectives can change template.", ResultError.Conflict);
            }

            var templateCheck = await planService.EnsureTemplateAllowedAsync(retrospective.Team.Workspace.Plan, request.TemplateType.Value, cancellationToken);
            if (!templateCheck.IsSuccess)
            {
                return Result<RetrospectiveDto>.Failure(templateCheck.Message, templateCheck.Error);
            }

            retrospective.ChangeTemplate(request.TemplateType.Value);
            var existingColumns = await db.RetrospectiveColumns
                .Where(c => c.RetrospectiveId == retrospectiveId)
                .ToListAsync(cancellationToken);
            db.RetrospectiveColumns.RemoveRange(existingColumns);
            var replacementColumns = request.TemplateType.Value
                .GetDefaultColumnTitles()
                .Select((title, index) => new RetrospectiveColumn(retrospectiveId, title, index));
            await db.RetrospectiveColumns.AddRangeAsync(replacementColumns, cancellationToken);
        }

        if (request.VotesPerParticipant.HasValue)
        {
            if (request.VotesPerParticipant is < 1 or > 50)
            {
                return Result<RetrospectiveDto>.Failure("Votes per participant must be between 1 and 50.");
            }

            retrospective.SetVotesPerParticipant(request.VotesPerParticipant.Value);
        }

        await db.SaveChangesAsync(cancellationToken);

        var participantCount = await db.Participants.CountAsync(p => p.RetrospectiveId == retrospectiveId, cancellationToken);
        var feedbackCount = await db.FeedbackItems.CountAsync(f => f.RetrospectiveId == retrospectiveId, cancellationToken);
        return Result<RetrospectiveDto>.Success(Map(retrospective, participantCount, feedbackCount));
    }

    public async Task<Result<RetrospectiveDto>> StartAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var result = await TransitionAsync(caller, retrospectiveId, retrospective => retrospective.Start(), cancellationToken);
        if (result.IsSuccess)
        {
            try
            {
                await teamNotificationService.NotifySessionStartedAsync(retrospectiveId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "Failed to send session-start notifications for retrospective {RetrospectiveId}.",
                    retrospectiveId);
            }
        }

        return result;
    }

    public async Task<Result<RetrospectiveDto>> StartIceBreakerAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        var turnOrder = await db.Participants
            .AsNoTracking()
            .Where(p => p.RetrospectiveId == retrospectiveId)
            .OrderBy(p => p.JoinedAt)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        ShuffleInPlace(turnOrder);

        try
        {
            retrospective.MoveToIceBreaker(turnOrder, IceBreakerTopics.RandomIndex());
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveDto>.Failure(ex.Message, ResultError.Conflict);
        }
        catch (ArgumentException ex)
        {
            return Result<RetrospectiveDto>.Failure(ex.Message, ResultError.Invalid);
        }

        await db.SaveChangesAsync(cancellationToken);
        await NotifyStatusAsync(retrospective, cancellationToken);
        metrics.RetrospectiveStatusChanged(retrospective.Status.ToString());
        logger.LogInformation("Retrospective {RetrospectiveId} moved to {Status}", retrospective.Id, retrospective.Status);
        return Result<RetrospectiveDto>.Success(await MapWithCountsAsync(retrospective, cancellationToken));
    }

    public Task<Result<RetrospectiveDto>> MoveToDiscussionAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default)
        => TransitionAsync(caller, retrospectiveId, r => r.MoveToDiscussion(), cancellationToken);

    public async Task<Result<RetrospectiveIceBreakerStateDto>> NextIceBreakerTopicAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveIceBreakerStateDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        try
        {
            retrospective.SetIceBreakerTopic(IceBreakerTopics.NextRandomIndex(retrospective.IceBreakerTopicIndex));
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveIceBreakerStateDto>.Failure(ex.Message, ResultError.Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        var participantIds = await GetParticipantIdsAsync(retrospective.Id, cancellationToken);
        var state = MapIceBreakerState(retrospective, participantIds);
        await notifier.IceBreakerStateChangedAsync(retrospective.Id, state, cancellationToken);
        return Result<RetrospectiveIceBreakerStateDto>.Success(state);
    }

    public async Task<Result<RetrospectiveIceBreakerStateDto>> NextIceBreakerSpeakerAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveIceBreakerStateDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        try
        {
            var participantIds = await GetParticipantIdsAsync(retrospective.Id, cancellationToken);
            foreach (var participantId in participantIds)
            {
                retrospective.IncludeInIceBreakerTurnOrder(participantId);
            }
            retrospective.AdvanceIceBreakerSpeaker();
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveIceBreakerStateDto>.Failure(ex.Message, ResultError.Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        var state = MapIceBreakerState(retrospective);
        await notifier.IceBreakerStateChangedAsync(retrospective.Id, state, cancellationToken);
        return Result<RetrospectiveIceBreakerStateDto>.Success(state);
    }

    public Task<Result<RetrospectiveDto>> CompleteAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default)
        => TransitionAsync(caller, retrospectiveId, r => r.Complete(), cancellationToken);

    public async Task<Result<RetrospectiveDto>> SetFeedbackLockedAsync(
        CallerContext caller,
        Guid retrospectiveId,
        bool locked,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        try
        {
            retrospective.SetFeedbackLocked(locked);
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveDto>.Failure(ex.Message, ResultError.Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        await NotifyStatusAsync(retrospective, cancellationToken);
        logger.LogInformation("Retrospective {RetrospectiveId} feedback lock set to {IsLocked}", retrospective.Id, retrospective.IsFeedbackLocked);
        return Result<RetrospectiveDto>.Success(await MapWithCountsAsync(retrospective, cancellationToken));
    }

    public async Task<Result<RetrospectiveReviewStateDto>> SetReviewStateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        UpdateReviewStateRequest request,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveReviewStateDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;

        if (request.Active)
        {
            if (request.Filter == ReviewFilterType.Participant)
            {
                if (!request.FilterParticipantId.HasValue)
                {
                    return Result<RetrospectiveReviewStateDto>.Failure(
                        "Select a participant to filter by.",
                        ResultError.Invalid);
                }

                var validFilterParticipant = await db.Participants.AnyAsync(
                    p => p.Id == request.FilterParticipantId.Value
                        && p.RetrospectiveId == retrospectiveId
                        && !p.IsAnonymous,
                    cancellationToken);
                if (!validFilterParticipant)
                {
                    return Result<RetrospectiveReviewStateDto>.Failure(
                        "Select a non-anonymous participant to filter by.",
                        ResultError.Invalid);
                }
            }

            if (request.SpeakerParticipantId.HasValue)
            {
                var validSpeaker = await db.Participants.AnyAsync(
                    p => p.Id == request.SpeakerParticipantId.Value
                        && p.RetrospectiveId == retrospectiveId
                        && !p.IsAnonymous,
                    cancellationToken);
                if (!validSpeaker)
                {
                    return Result<RetrospectiveReviewStateDto>.Failure(
                        "The selected speaker must be a non-anonymous participant.",
                        ResultError.Invalid);
                }
            }
        }

        try
        {
            retrospective.SetReviewState(
                request.Active,
                request.Filter,
                request.FilterParticipantId,
                request.SpeakerParticipantId,
                request.FocusActive,
                request.FocusEntryKey);
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveReviewStateDto>.Failure(ex.Message, ResultError.Conflict);
        }
        catch (ArgumentException ex)
        {
            return Result<RetrospectiveReviewStateDto>.Failure(ex.Message, ResultError.Invalid);
        }

        await db.SaveChangesAsync(cancellationToken);
        var state = MapReviewState(retrospective);
        await notifier.ReviewStateChangedAsync(retrospective.Id, state, cancellationToken);
        return Result<RetrospectiveReviewStateDto>.Success(state);
    }

    public async Task<Result<List<ParticipantDto>>> GetParticipantsAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<List<ParticipantDto>>.Failure(accessible.Message, accessible.Error);
        }

        var accessContext = accessible.Data!;
        var currentParticipantId = accessContext.ParticipantId;
        var participants = await db.Participants
            .AsNoTracking()
            .Where(p => p.RetrospectiveId == retrospectiveId)
            .OrderBy(p => p.JoinedAt)
            .ToListAsync(cancellationToken);

        return Result<List<ParticipantDto>>.Success(
            participants
                .Select(p => p.ToDto(accessContext.CreatedByUserId, currentParticipantId))
                .ToList());
    }

    public async Task<Result<InvitationResponse>> GenerateInvitationAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<InvitationResponse>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        if (retrospective.Status == RetrospectiveStatus.Completed)
        {
            return Result<InvitationResponse>.Failure("Completed retrospectives cannot be shared.", ResultError.Conflict);
        }

        var token = GenerateToken();
        var expiresAt = DateTime.UtcNow.AddDays(InvitationLifetimeDays);
        retrospective.SetInvitation(HashToken(token), expiresAt);
        await db.SaveChangesAsync(cancellationToken);
        metrics.InvitationGenerated();
        logger.LogInformation("Invitation generated for retrospective {RetrospectiveId}", retrospectiveId);

        return Result<InvitationResponse>.Success(new InvitationResponse
        {
            Token = token,
            ExpiresAt = expiresAt
        });
    }

    public async Task<Result<bool>> RevokeInvitationAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<bool>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        facilitatorCheck.Data!.RevokeInvitation();
        await db.SaveChangesAsync(cancellationToken);
        metrics.InvitationRevoked();
        logger.LogInformation("Invitation revoked for retrospective {RetrospectiveId}", retrospectiveId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<JoinRetrospectiveResponse>> JoinAsync(
        CallerContext caller,
        Guid retrospectiveId,
        JoinRetrospectiveRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!caller.UserId.HasValue)
        {
            return Result<JoinRetrospectiveResponse>.Failure("Sign in to join this retrospective.", ResultError.Unauthorized);
        }

        var retrospective = await db.Retrospectives
            .Include(r => r.Team)
            .SingleOrDefaultAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<JoinRetrospectiveResponse>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        var userId = caller.UserId.Value;
        var hasTeamAccess = await accessPolicy.CanAccessTeamAsync(
            userId,
            retrospective.Team.WorkspaceId,
            retrospective.TeamId,
            cancellationToken);
        if (!hasTeamAccess)
        {
            return Result<JoinRetrospectiveResponse>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        if (retrospective.Status == RetrospectiveStatus.Draft && retrospective.CreatedByUserId != userId)
        {
            return Result<JoinRetrospectiveResponse>.Failure("This retrospective has not started yet.", ResultError.Conflict);
        }

        if (retrospective.Status == RetrospectiveStatus.Completed)
        {
            return Result<JoinRetrospectiveResponse>.Failure("This retrospective is complete and read-only.", ResultError.Conflict);
        }

        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
        var participant = await db.Participants
            .SingleOrDefaultAsync(p => p.RetrospectiveId == retrospectiveId && p.UserId == userId, cancellationToken);
        if (participant is null)
        {
            var planCheck = await planService.EnsureCanAddParticipantAsync(
                retrospective.Team.WorkspaceId,
                retrospectiveId,
                cancellationToken);
            if (!planCheck.IsSuccess)
            {
                return Result<JoinRetrospectiveResponse>.Failure(planCheck.Message, planCheck.Error);
            }

            var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? user.DisplayName : request.DisplayName.Trim();
            participant = new RetrospectiveParticipant(retrospectiveId, userId, displayName, request.IsAnonymous);
            await db.Participants.AddAsync(participant, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            participant.TouchPresence();
            await db.SaveChangesAsync(cancellationToken);
        }

        if (retrospective.IncludeInIceBreakerTurnOrder(participant.Id))
        {
            await db.SaveChangesAsync(cancellationToken);
            await notifier.IceBreakerStateChangedAsync(retrospective.Id, MapIceBreakerState(retrospective), cancellationToken);
        }

        metrics.ParticipantJoined(retrospective.CreatedByUserId == userId, participant.IsAnonymous);
        var token = jwtTokenService.CreateParticipantToken(participant.Id, retrospectiveId, userId);
        return Result<JoinRetrospectiveResponse>.Success(new JoinRetrospectiveResponse
        {
            Token = token,
            ParticipantId = participant.Id,
            RetrospectiveId = retrospectiveId,
            DisplayName = participant.PublicDisplayName(),
            IsAnonymous = participant.IsAnonymous,
            IsFacilitator = retrospective.CreatedByUserId == userId
        });
    }

    public async Task<Result<JoinRetrospectiveResponse>> JoinByInvitationAsync(
        CallerContext caller,
        string token,
        JoinRetrospectiveRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Result<JoinRetrospectiveResponse>.Failure("An invitation token is required.");
        }

        var hash = HashToken(token);
        var retrospective = await db.Retrospectives
            .Include(r => r.Team)
            .SingleOrDefaultAsync(r =>
                r.InvitationTokenHash == hash &&
                r.InvitationRevokedAt == null &&
                (r.InvitationTokenExpiresAt == null || r.InvitationTokenExpiresAt > DateTime.UtcNow),
                cancellationToken);
        if (retrospective is null)
        {
            return Result<JoinRetrospectiveResponse>.Failure("This invitation link is invalid or has expired.", ResultError.NotFound);
        }

        if (retrospective.Status is RetrospectiveStatus.Draft or RetrospectiveStatus.Completed)
        {
            return Result<JoinRetrospectiveResponse>.Failure("This retrospective is not accepting participants.", ResultError.Conflict);
        }

        RetrospectiveParticipant participant;
        if (caller.UserId.HasValue)
        {
            var userId = caller.UserId.Value;
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
            var existing = await db.Participants
                .SingleOrDefaultAsync(p => p.RetrospectiveId == retrospective.Id && p.UserId == userId, cancellationToken);
            if (existing is not null)
            {
                existing.TouchPresence();
                await db.SaveChangesAsync(cancellationToken);
                participant = existing;
            }
            else
            {
                var planCheck = await planService.EnsureCanAddParticipantAsync(
                    retrospective.Team.WorkspaceId,
                    retrospective.Id,
                    cancellationToken);
                if (!planCheck.IsSuccess)
                {
                    return Result<JoinRetrospectiveResponse>.Failure(planCheck.Message, planCheck.Error);
                }

                var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? user.DisplayName : request.DisplayName.Trim();
                participant = new RetrospectiveParticipant(retrospective.Id, userId, displayName, request.IsAnonymous);
                await db.Participants.AddAsync(participant, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
        else
        {
            var planCheck = await planService.EnsureCanAddParticipantAsync(
                retrospective.Team.WorkspaceId,
                retrospective.Id,
                cancellationToken);
            if (!planCheck.IsSuccess)
            {
                return Result<JoinRetrospectiveResponse>.Failure(planCheck.Message, planCheck.Error);
            }

            var rawName = string.IsNullOrWhiteSpace(request.DisplayName) ? "Guest" : request.DisplayName.Trim();
            var isAnonymous = request.IsAnonymous || string.IsNullOrWhiteSpace(request.DisplayName);
            participant = new RetrospectiveParticipant(retrospective.Id, null, rawName, isAnonymous);
            await db.Participants.AddAsync(participant, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (retrospective.IncludeInIceBreakerTurnOrder(participant.Id))
        {
            await db.SaveChangesAsync(cancellationToken);
            await notifier.IceBreakerStateChangedAsync(retrospective.Id, MapIceBreakerState(retrospective), cancellationToken);
        }

        metrics.ParticipantJoined(
            participant.UserId.HasValue && participant.UserId.Value == retrospective.CreatedByUserId,
            participant.IsAnonymous);
        var jwt = jwtTokenService.CreateParticipantToken(participant.Id, retrospective.Id, participant.UserId);
        return Result<JoinRetrospectiveResponse>.Success(new JoinRetrospectiveResponse
        {
            Token = jwt,
            ParticipantId = participant.Id,
            RetrospectiveId = retrospective.Id,
            DisplayName = participant.PublicDisplayName(),
            IsAnonymous = participant.IsAnonymous,
            IsFacilitator = participant.UserId.HasValue && participant.UserId.Value == retrospective.CreatedByUserId
        });
    }

    public async Task<Result<bool>> CanAccessAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        return accessible.IsSuccess
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(accessible.Message, accessible.Error);
    }

    private async Task<Result<RetrospectiveDto>> TransitionAsync(
        CallerContext caller,
        Guid retrospectiveId,
        Action<Retrospective> transition,
        CancellationToken cancellationToken)
    {
        var facilitatorCheck = await RequireFacilitatorAsync(caller, retrospectiveId, tracking: true, cancellationToken);
        if (!facilitatorCheck.IsSuccess)
        {
            return Result<RetrospectiveDto>.Failure(facilitatorCheck.Message, facilitatorCheck.Error);
        }

        var retrospective = facilitatorCheck.Data!;
        try
        {
            transition(retrospective);
        }
        catch (InvalidOperationException ex)
        {
            return Result<RetrospectiveDto>.Failure(ex.Message, ResultError.Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        await NotifyStatusAsync(retrospective, cancellationToken);
        metrics.RetrospectiveStatusChanged(retrospective.Status.ToString());
        logger.LogInformation("Retrospective {RetrospectiveId} moved to {Status}", retrospective.Id, retrospective.Status);
        return Result<RetrospectiveDto>.Success(await MapWithCountsAsync(retrospective, cancellationToken));
    }

    private async Task<Result<Retrospective>> RequireFacilitatorAsync(
        CallerContext caller,
        Guid retrospectiveId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        var query = db.Retrospectives
            .Include(r => r.Team)
            .ThenInclude(t => t.Workspace)
            .Include(r => r.CreatedBy)
            .AsQueryable();
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        var retrospective = await query.SingleOrDefaultAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<Retrospective>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        if (!caller.UserId.HasValue || caller.UserId.Value != retrospective.CreatedByUserId)
        {
            return Result<Retrospective>.Failure("Only the facilitator can perform this action.", ResultError.Forbidden);
        }

        return Result<Retrospective>.Success(retrospective);
    }

    private async Task<RetrospectiveDto> MapWithCountsAsync(Retrospective retrospective, CancellationToken cancellationToken)
    {
        var participantCount = await db.Participants.CountAsync(p => p.RetrospectiveId == retrospective.Id, cancellationToken);
        var feedbackCount = await db.FeedbackItems.CountAsync(f => f.RetrospectiveId == retrospective.Id, cancellationToken);
        return Map(retrospective, participantCount, feedbackCount);
    }

    private async Task NotifyStatusAsync(Retrospective retrospective, CancellationToken cancellationToken)
    {
        await notifier.RetrospectiveStatusChangedAsync(
            retrospective.Id,
            new RetrospectiveStatusChangedEvent
            {
                RetrospectiveId = retrospective.Id,
                Status = retrospective.Status,
                IsFeedbackLocked = retrospective.IsFeedbackLocked,
                StartsAt = retrospective.StartsAt,
                CompletedAt = retrospective.CompletedAt,
                IceBreaker = MapIceBreakerState(retrospective)
            },
            cancellationToken);
    }

    private static RetrospectiveDto Map(
        Retrospective retrospective,
        int participantCount,
        int feedbackCount,
        Team? team = null,
        Workspace? workspace = null,
        User? createdBy = null)
    {
        var resolvedTeam = team ?? retrospective.Team;
        var resolvedWorkspace = workspace ?? resolvedTeam?.Workspace;
        var resolvedCreator = createdBy ?? retrospective.CreatedBy;
        return new RetrospectiveDto
        {
            Id = retrospective.Id,
            TeamId = retrospective.TeamId,
            TeamName = resolvedTeam?.Name ?? string.Empty,
            WorkspaceId = resolvedTeam?.WorkspaceId ?? Guid.Empty,
            WorkspaceName = resolvedWorkspace?.Name ?? string.Empty,
            WorkspacePlan = resolvedWorkspace?.Plan ?? WorkspacePlan.Free,
            Title = retrospective.Title,
            TemplateType = retrospective.TemplateType,
            Status = retrospective.Status,
            FacilitatorDisplayName = resolvedCreator?.DisplayName ?? string.Empty,
            StartsAt = retrospective.StartsAt,
            CompletedAt = retrospective.CompletedAt,
            CreatedAt = retrospective.CreatedAt,
            UpdatedAt = retrospective.UpdatedAt,
            VotesPerParticipant = retrospective.VotesPerParticipant,
            IsFeedbackLocked = retrospective.IsFeedbackLocked,
            ParticipantCount = participantCount,
            FeedbackCount = feedbackCount,
            InvitationExpiresAt = retrospective.InvitationTokenExpiresAt,
            InvitationIsActive = IsInvitationActive(retrospective)
        };
    }

    private static RetrospectiveDto Map(
        Retrospective retrospective,
        Team team,
        Workspace workspace,
        User createdBy,
        int participantCount,
        int feedbackCount)
        => Map(retrospective, participantCount, feedbackCount, team, workspace, createdBy);

    private static RetrospectiveReviewStateDto MapReviewState(Retrospective retrospective) => new()
    {
        Active = retrospective.IsReviewModeActive,
        Filter = retrospective.ReviewFilter,
        FilterParticipantId = retrospective.ReviewFilterParticipantId,
        SpeakerParticipantId = retrospective.ReviewSpeakerParticipantId,
        FocusActive = retrospective.IsFocusModeActive,
        FocusEntryKey = retrospective.FocusEntryKey
    };

    private async Task<List<Guid>> GetParticipantIdsAsync(Guid retrospectiveId, CancellationToken cancellationToken)
        => await db.Participants
            .AsNoTracking()
            .Where(p => p.RetrospectiveId == retrospectiveId)
            .OrderBy(p => p.JoinedAt)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

    private static RetrospectiveIceBreakerStateDto MapIceBreakerState(
        Retrospective retrospective,
        IEnumerable<Guid>? participantIds = null)
    {
        if (retrospective.Status != RetrospectiveStatus.IceBreaker)
        {
            return new RetrospectiveIceBreakerStateDto();
        }

        var turnOrder = retrospective.GetIceBreakerTurnOrder().ToList();
        if (participantIds is not null)
        {
            foreach (var participantId in participantIds)
            {
                if (!turnOrder.Contains(participantId))
                {
                    turnOrder.Add(participantId);
                }
            }
        }

        var currentSpeakerId = retrospective.CurrentIceBreakerSpeakerId;
        if (!currentSpeakerId.HasValue && turnOrder.Count > 0)
        {
            currentSpeakerId = turnOrder[0];
        }

        return new RetrospectiveIceBreakerStateDto
        {
            TopicIndex = retrospective.IceBreakerTopicIndex,
            Topic = IceBreakerTopics.Get(retrospective.IceBreakerTopicIndex),
            TurnOrder = turnOrder,
            CurrentSpeakerParticipantId = currentSpeakerId
        };
    }

    private static void ShuffleInPlace<T>(IList<T> items)
    {
        for (var index = items.Count - 1; index > 0; index--)
        {
            var swapIndex = Random.Shared.Next(index + 1);
            (items[index], items[swapIndex]) = (items[swapIndex], items[index]);
        }
    }

    private static bool IsInvitationActive(Retrospective retrospective)
        => retrospective.InvitationTokenHash is not null &&
           retrospective.InvitationRevokedAt is null &&
           (retrospective.InvitationTokenExpiresAt is null || retrospective.InvitationTokenExpiresAt > DateTime.UtcNow);

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string HashToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
