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

        if (request.ColumnId == Guid.Empty)
        {
            return Result<FeedbackGroupDto>.Failure("A tab is required for the group.");
        }

        var columnExists = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ColumnId && c.RetrospectiveId == retrospectiveId, cancellationToken);
        if (!columnExists)
        {
            return Result<FeedbackGroupDto>.Failure("Tab not found.", ResultError.NotFound);
        }

        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackGroupDto>.Failure("Groups can only be created during the discussion stage.", ResultError.Conflict);
        }

        var group = new FeedbackGroup(retrospectiveId, request.ColumnId, request.Title, accessContext.ParticipantId!.Value);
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

        var validation = ValidateTitle(request.Title, allowEmpty: true);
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
        if (item.ColumnId != group.ColumnId)
        {
            item.MoveToColumn(group.ColumnId);
        }

        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackGrouped();
        var response = item.ToDto(accessContext.ParticipantId);
        await notifier.FeedbackMovedAsync(item.RetrospectiveId, item.ToDto(null), cancellationToken);

        return Result<FeedbackDto>.Success(response);
    }

    public async Task<Result<GroupWithFeedbackResponse>> GroupWithAsync(
        CallerContext caller,
        Guid feedbackId,
        GroupWithFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TargetFeedbackId == Guid.Empty || request.TargetFeedbackId == feedbackId)
        {
            return Result<GroupWithFeedbackResponse>.Failure("Choose a different card to group with.");
        }

        var items = await db.FeedbackItems
            .WithDetails()
            .Include(f => f.Group)
            .Where(f => f.Id == feedbackId || f.Id == request.TargetFeedbackId)
            .ToListAsync(cancellationToken);
        var source = items.SingleOrDefault(f => f.Id == feedbackId);
        var target = items.SingleOrDefault(f => f.Id == request.TargetFeedbackId);
        if (source is null || target is null || source.RetrospectiveId != target.RetrospectiveId)
        {
            return Result<GroupWithFeedbackResponse>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, source.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<GroupWithFeedbackResponse>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<GroupWithFeedbackResponse>.Failure("Feedback can only be grouped during the discussion stage.", ResultError.Conflict);
        }

        var movedItems = new List<FeedbackItem>();
        FeedbackGroup group;
        var groupCreated = false;
        var previousGroupId = source.GroupId;

        if (target.GroupId.HasValue)
        {
            var existingGroup = target.Group
                ?? await db.FeedbackGroups.SingleOrDefaultAsync(
                    g => g.Id == target.GroupId.Value && g.RetrospectiveId == source.RetrospectiveId,
                    cancellationToken);
            if (existingGroup is null || existingGroup.RetrospectiveId != source.RetrospectiveId)
            {
                return Result<GroupWithFeedbackResponse>.Failure("Group not found.", ResultError.NotFound);
            }

            group = existingGroup;
            if (source.GroupId != group.Id || source.ColumnId != group.ColumnId)
            {
                source.AssignGroup(group.Id);
                if (source.ColumnId != group.ColumnId)
                {
                    source.MoveToColumn(group.ColumnId);
                }

                movedItems.Add(source);
            }
        }
        else
        {
            group = new FeedbackGroup(
                source.RetrospectiveId,
                target.ColumnId,
                null,
                accessContext.ParticipantId!.Value);
            await db.FeedbackGroups.AddAsync(group, cancellationToken);

            target.AssignGroup(group.Id);
            movedItems.Add(target);

            source.AssignGroup(group.Id);
            if (source.ColumnId != target.ColumnId)
            {
                source.MoveToColumn(target.ColumnId);
            }

            movedItems.Add(source);
            groupCreated = true;
        }

        FeedbackItem? remainingPreviousGroupItem = null;
        Guid? dissolvedPreviousGroupId = null;
        if (previousGroupId.HasValue && source.GroupId != previousGroupId)
        {
            var remainingMembers = await db.FeedbackItems
                .WithDetails()
                .Where(f => f.GroupId == previousGroupId.Value && f.Id != source.Id)
                .ToListAsync(cancellationToken);
            if (remainingMembers.Count <= 1)
            {
                if (remainingMembers.Count == 1)
                {
                    remainingPreviousGroupItem = remainingMembers[0];
                    remainingPreviousGroupItem.AssignGroup(null);
                }

                var previousGroup = await db.FeedbackGroups
                    .SingleOrDefaultAsync(g => g.Id == previousGroupId.Value, cancellationToken);
                if (previousGroup is not null)
                {
                    db.FeedbackGroups.Remove(previousGroup);
                    dissolvedPreviousGroupId = previousGroup.Id;
                }
            }
        }

        if (movedItems.Count > 0 || dissolvedPreviousGroupId.HasValue)
        {
            await db.SaveChangesAsync(cancellationToken);
            if (groupCreated)
            {
                metrics.FeedbackGroupCreated();
            }

            foreach (var _ in movedItems)
            {
                metrics.FeedbackGrouped();
            }

            if (dissolvedPreviousGroupId.HasValue)
            {
                metrics.FeedbackGroupDeleted();
            }
        }

        var feedbackCount = await db.FeedbackItems.CountAsync(f => f.GroupId == group.Id, cancellationToken);
        var groupDto = group.ToDto(feedbackCount);
        if (groupCreated)
        {
            await notifier.FeedbackGroupCreatedAsync(source.RetrospectiveId, groupDto, cancellationToken);
        }

        if (dissolvedPreviousGroupId.HasValue)
        {
            await notifier.FeedbackGroupDeletedAsync(
                source.RetrospectiveId,
                new FeedbackGroupDeletedEvent
                {
                    FeedbackGroupId = dissolvedPreviousGroupId.Value,
                    RetrospectiveId = source.RetrospectiveId
                },
                cancellationToken);
        }

        foreach (var item in movedItems)
        {
            await notifier.FeedbackMovedAsync(source.RetrospectiveId, item.ToDto(null), cancellationToken);
        }

        if (remainingPreviousGroupItem is not null)
        {
            await notifier.FeedbackMovedAsync(
                source.RetrospectiveId,
                remainingPreviousGroupItem.ToDto(null),
                cancellationToken);
        }

        return Result<GroupWithFeedbackResponse>.Success(new GroupWithFeedbackResponse
        {
            Group = groupDto,
            MovedFeedbackIds = movedItems.Select(item => item.Id).ToList()
        });
    }

    private static string? ValidateTitle(string? title, bool allowEmpty = false)
    {
        if (!allowEmpty && string.IsNullOrWhiteSpace(title))
        {
            return "Group title is required.";
        }

        return !string.IsNullOrWhiteSpace(title) && title.Trim().Length > MaxTitleLength
            ? $"Group title must be {MaxTitleLength} characters or fewer."
            : null;
    }
}
