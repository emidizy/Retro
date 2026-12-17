using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Feedback;
using Retro.Application.Dtos.Groups;
using Retro.Application.Dtos.Realtime;
using Retro.Application.Mappings;
using Retro.Application.Retrospectives;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Feedback;

public interface IGroupService
{
    Task<Result<FeedbackGroupDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateFeedbackGroupRequest request, CancellationToken cancellationToken = default);

    Task<Result<FeedbackGroupDto>> UpdateAsync(CallerContext caller, Guid groupId, UpdateFeedbackGroupRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid groupId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> AddFeedbackAsync(CallerContext caller, Guid groupId, AddFeedbackToGroupRequest request, CancellationToken cancellationToken = default);
}

public sealed class GroupService(
    IRetroDbContext db,
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier) : IGroupService
{
    private const int MaxTitleLength = 200;

    public async Task<Result<FeedbackGroupDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateFeedbackGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessService.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackGroupDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var validation = ValidateTitle(request.Title);
        if (validation is not null)
        {
            return Result<FeedbackGroupDto>.Failure(validation);
        }

        var retrospective = await db.Retrospectives.AsNoTracking().SingleAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackGroupDto>.Failure("Groups can only be created during the discussion stage.", ResultError.Conflict);
        }

        var group = new FeedbackGroup(retrospectiveId, request.Title, participantResult.Data!.Id);
        await db.FeedbackGroups.AddAsync(group, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var dto = group.ToDto(0);
        await notifier.NotifyAsync(retrospectiveId, RetrospectiveEventType.FeedbackGroupCreated, dto, cancellationToken);
        return Result<FeedbackGroupDto>.Success(dto);
    }

    public async Task<Result<FeedbackGroupDto>> UpdateAsync(
        CallerContext caller,
        Guid groupId,
        UpdateFeedbackGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var group = await db.FeedbackGroups
            .Include(g => g.Retrospective)
            .Include(g => g.FeedbackItems)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<FeedbackGroupDto>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackGroupDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (group.Retrospective.Status != RetrospectiveStatus.Discussing)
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

        var dto = group.ToDto(group.FeedbackItems.Count);
        await notifier.NotifyAsync(group.RetrospectiveId, RetrospectiveEventType.FeedbackGroupUpdated, dto, cancellationToken);
        return Result<FeedbackGroupDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteAsync(CallerContext caller, Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await db.FeedbackGroups
            .Include(g => g.Retrospective)
            .Include(g => g.FeedbackItems)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<bool>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<bool>.Failure(participantResult.Message, participantResult.Error);
        }

        if (group.Retrospective.Status != RetrospectiveStatus.Discussing)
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

        await notifier.NotifyAsync(
            retrospectiveId,
            RetrospectiveEventType.FeedbackGroupDeleted,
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
            .Include(g => g.Retrospective)
            .SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is null)
        {
            return Result<FeedbackDto>.Failure("Group not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, group.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (group.Retrospective.Status != RetrospectiveStatus.Discussing)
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
        var response = item.ToDto(participantResult.Data!.Id);
        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.FeedbackMoved,
            item.ToDto(null),
            cancellationToken);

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
