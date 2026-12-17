using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;
using Retro.Application.Feedback.Mappings;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Feedback.Services;

public sealed class GroupService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetrospectiveNotifier notifier,
    IRetroMetrics metrics) : IGroupService
{
    private const int MaxTitleLength = 200;

    public async Task<Result<FeedbackGroupDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateFeedbackGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessPolicy.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackGroupDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        var validation = ValidateTitle(request.Title);
        if (validation is not null)
        {
            return Result<FeedbackGroupDto>.Failure(validation);
        }

        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackGroupDto>.Failure("Groups can only be created during the discussion stage.", ResultError.Conflict);
        }

        var group = new FeedbackGroup(retrospectiveId, request.Title, accessContext.ParticipantId!.Value);
        await db.FeedbackGroups.AddAsync(group, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackGroupCreated();

        var dto = group.ToDto(0);
        await notifier.FeedbackGroupCreatedAsync(retrospectiveId, dto, cancellationToken);
        return Result<FeedbackGroupDto>.Success(dto);
    }

    public async Task<Result<FeedbackGroupDto>> UpdateAsync(
        CallerContext caller,
        Guid groupId,
        UpdateFeedbackGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var group = await db.FeedbackGroups
            .Include(g => g.FeedbackItems)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<FeedbackGroupDto>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackGroupDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (participantResult.Data!.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackGroupDto>.Failure("Groups can only be changed during the discussion stage.", ResultError.Conflict);
        }

        var validation = ValidateTitle(request.Title);
        if (validation is not null)
        {
            return Result<FeedbackGroupDto>.Failure(validation);
        }

        group.Rename(request.Title);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackGroupUpdated();

        var dto = group.ToDto(group.FeedbackItems.Count);
        await notifier.FeedbackGroupUpdatedAsync(group.RetrospectiveId, dto, cancellationToken);
        return Result<FeedbackGroupDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteAsync(CallerContext caller, Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await db.FeedbackGroups
            .Include(g => g.FeedbackItems)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<bool>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<bool>.Failure(participantResult.Message, participantResult.Error);
        }

        if (participantResult.Data!.Status != RetrospectiveStatus.Discussing)
        {
            return Result<bool>.Failure("Groups can only be deleted during the discussion stage.", ResultError.Conflict);
        }

        var retrospectiveId = group.RetrospectiveId;
        foreach (var item in group.FeedbackItems)
        {
            item.AssignGroup(null);
        }

        db.FeedbackGroups.Remove(group);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackGroupDeleted();

        await notifier.FeedbackGroupDeletedAsync(
            retrospectiveId,
            new FeedbackGroupDeletedEvent { FeedbackGroupId = groupId, RetrospectiveId = retrospectiveId },
            cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<FeedbackDto>> AddFeedbackAsync(
        CallerContext caller,
        Guid groupId,
        AddFeedbackToGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var group = await db.FeedbackGroups
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<FeedbackDto>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackDto>.Failure("Feedback can only be grouped during the discussion stage.", ResultError.Conflict);
        }

        var item = await db.FeedbackItems
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == request.FeedbackItemId && f.RetrospectiveId == group.RetrospectiveId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        item.AssignGroup(group.Id);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackGrouped();
        var response = item.ToDto(accessContext.ParticipantId);
        await notifier.FeedbackMovedAsync(item.RetrospectiveId, item.ToDto(null), cancellationToken);

        return Result<FeedbackDto>.Success(response);
    }

    private static string? ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Group title is required.";
        }

        return title.Trim().Length > MaxTitleLength
            ? $"Group title must be {MaxTitleLength} characters or fewer."
            : null;
    }
}
