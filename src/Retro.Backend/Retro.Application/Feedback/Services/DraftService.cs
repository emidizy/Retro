using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;
using Retro.Application.Feedback.Mappings;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Feedback.Services;

public sealed class DraftService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetrospectiveNotifier notifier,
    IRetroMetrics metrics) : IDraftService
{
    private const int MaxContentLength = 2000;

    public async Task<Result<List<FeedbackDraftDto>>> ListAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessPolicy.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<List<FeedbackDraftDto>>.Failure(participantResult.Message, participantResult.Error);
        }

        var participantId = participantResult.Data!.ParticipantId!.Value;
        var drafts = await db.FeedbackDrafts
            .AsNoTracking()
            .Where(d => d.RetrospectiveId == retrospectiveId && d.ParticipantId == participantId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);

        return Result<List<FeedbackDraftDto>>.Success(drafts.Select(d => d.ToDto()).ToList());
    }

    public async Task<Result<FeedbackDraftDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessPolicy.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDraftDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDraftDto>.Failure("Drafts can only be created while the retrospective is active.", ResultError.Conflict);
        }

        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDraftDto>.Failure(validation);
        }

        var columnExists = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ColumnId && c.RetrospectiveId == retrospectiveId, cancellationToken);
        if (!columnExists)
        {
            return Result<FeedbackDraftDto>.Failure("A valid tab for this retrospective is required.");
        }

        var draft = new FeedbackDraft(
            retrospectiveId,
            accessContext.ParticipantId!.Value,
            request.ColumnId,
            request.Content,
            request.IsAnonymous || accessContext.IsParticipantAnonymous,
            request.IsPrivate);
        await db.FeedbackDrafts.AddAsync(draft, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return Result<FeedbackDraftDto>.Success(draft.ToDto());
    }

    public async Task<Result<FeedbackDraftDto>> UpdateAsync(
        CallerContext caller,
        Guid draftId,
        UpdateDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var draft = await db.FeedbackDrafts.SingleOrDefaultAsync(d => d.Id == draftId, cancellationToken);
        if (draft is null)
        {
            return Result<FeedbackDraftDto>.Failure("Draft not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, draft.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDraftDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (draft.ParticipantId != accessContext.ParticipantId)
        {
            return Result<FeedbackDraftDto>.Failure("You can only edit your own drafts.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDraftDto>.Failure("Drafts can only be edited while the retrospective is active.", ResultError.Conflict);
        }

        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDraftDto>.Failure(validation);
        }

        var columnExists = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ColumnId && c.RetrospectiveId == draft.RetrospectiveId, cancellationToken);
        if (!columnExists)
        {
            return Result<FeedbackDraftDto>.Failure("A valid tab for this retrospective is required.");
        }

        draft.Edit(request.Content, request.ColumnId, request.IsAnonymous || accessContext.IsParticipantAnonymous, request.IsPrivate);
        await db.SaveChangesAsync(cancellationToken);
        return Result<FeedbackDraftDto>.Success(draft.ToDto());
    }

    public async Task<Result<bool>> DeleteAsync(
        CallerContext caller,
        Guid draftId,
        CancellationToken cancellationToken = default)
    {
        var draft = await db.FeedbackDrafts.SingleOrDefaultAsync(d => d.Id == draftId, cancellationToken);
        if (draft is null)
        {
            return Result<bool>.Failure("Draft not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, draft.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<bool>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (draft.ParticipantId != accessContext.ParticipantId)
        {
            return Result<bool>.Failure("You can only delete your own drafts.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<bool>.Failure("Drafts can only be deleted while the retrospective is active.", ResultError.Conflict);
        }

        db.FeedbackDrafts.Remove(draft);
        await db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    public async Task<Result<FeedbackDto>> PublishAsync(
        CallerContext caller,
        Guid draftId,
        CancellationToken cancellationToken = default)
    {
        var draft = await db.FeedbackDrafts.SingleOrDefaultAsync(d => d.Id == draftId, cancellationToken);
        if (draft is null)
        {
            return Result<FeedbackDto>.Failure("Draft not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, draft.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (draft.ParticipantId != accessContext.ParticipantId)
        {
            return Result<FeedbackDto>.Failure("You can only publish your own drafts.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Drafts can only be published while the retrospective is active.", ResultError.Conflict);
        }

        if (accessContext.IsFeedbackLocked)
        {
            return Result<FeedbackDto>.Failure("Feedback submissions are locked.", ResultError.Conflict);
        }

        var validation = ValidateContent(draft.Content);
        if (validation is not null)
        {
            return Result<FeedbackDto>.Failure(validation);
        }

        var columnExists = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == draft.ColumnId && c.RetrospectiveId == draft.RetrospectiveId, cancellationToken);
        if (!columnExists)
        {
            return Result<FeedbackDto>.Failure("A valid tab for this retrospective is required.");
        }

        var participantId = accessContext.ParticipantId!.Value;
        var normalized = draft.Content.Trim().ToLower();
        var duplicate = await db.FeedbackItems
            .AsNoTracking()
            .AnyAsync(f =>
                f.RetrospectiveId == draft.RetrospectiveId &&
                f.ParticipantId == participantId &&
                f.Content.ToLower() == normalized,
                cancellationToken);
        if (duplicate)
        {
            return Result<FeedbackDto>.Failure("This feedback has already been submitted.", ResultError.Conflict);
        }

        var isAnonymous = draft.IsAnonymous || accessContext.IsParticipantAnonymous;
        var retrospectiveId = draft.RetrospectiveId;
        var item = new FeedbackItem(retrospectiveId, participantId, draft.Content, draft.ColumnId, isAnonymous, draft.IsPrivate);
        await db.FeedbackItems.AddAsync(item, cancellationToken);
        db.FeedbackDrafts.Remove(draft);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackCreated(isAnonymous);

        var saved = await db.FeedbackItems
            .AsNoTracking()
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == item.Id, cancellationToken);
        if (saved is null)
        {
            return Result<FeedbackDto>.Failure("Feedback could not be loaded after publishing.");
        }

        await notifier.FeedbackCreatedAsync(retrospectiveId, saved.ToDto(null), cancellationToken);
        return Result<FeedbackDto>.Success(saved.ToDto(participantId));
    }

    public async Task<Result<List<FeedbackDto>>> PublishAllAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessPolicy.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<List<FeedbackDto>>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<List<FeedbackDto>>.Failure("Drafts can only be published while the retrospective is active.", ResultError.Conflict);
        }

        if (accessContext.IsFeedbackLocked)
        {
            return Result<List<FeedbackDto>>.Failure("Feedback submissions are locked.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
        var drafts = await db.FeedbackDrafts
            .Where(d => d.RetrospectiveId == retrospectiveId && d.ParticipantId == participantId)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
        if (drafts.Count == 0)
        {
            return Result<List<FeedbackDto>>.Success([]);
        }

        var invalidContent = drafts.FirstOrDefault(d => ValidateContent(d.Content) is not null);
        if (invalidContent is not null)
        {
            return Result<List<FeedbackDto>>.Failure(ValidateContent(invalidContent.Content)!);
        }

        var columnIds = drafts.Select(d => d.ColumnId).Distinct().ToList();
        var validColumnIds = await db.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == retrospectiveId && columnIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        if (drafts.Any(d => !validColumnIds.Contains(d.ColumnId)))
        {
            return Result<List<FeedbackDto>>.Failure("A draft references a tab that no longer exists. Update it before posting.");
        }

        if (drafts
            .GroupBy(d => d.Content.Trim().ToLowerInvariant())
            .Any(entries => entries.Count() > 1))
        {
            return Result<List<FeedbackDto>>.Failure(
                "Two drafts have the same content. Edit or delete one before posting.",
                ResultError.Conflict);
        }

        var normalizedContents = drafts.Select(d => d.Content.Trim().ToLower()).ToList();
        var existingDuplicate = await db.FeedbackItems
            .AsNoTracking()
            .AnyAsync(
                f => f.RetrospectiveId == retrospectiveId &&
                     f.ParticipantId == participantId &&
                     normalizedContents.Contains(f.Content.ToLower()),
                cancellationToken);
        if (existingDuplicate)
        {
            return Result<List<FeedbackDto>>.Failure(
                "One of your drafts matches feedback already posted. Edit or delete it before posting.",
                ResultError.Conflict);
        }

        var createdItems = new List<FeedbackItem>();
        foreach (var draft in drafts)
        {
            var item = new FeedbackItem(
                retrospectiveId,
                participantId,
                draft.Content,
                draft.ColumnId,
                draft.IsAnonymous || accessContext.IsParticipantAnonymous,
                draft.IsPrivate);
            await db.FeedbackItems.AddAsync(item, cancellationToken);
            db.FeedbackDrafts.Remove(draft);
            createdItems.Add(item);
        }

        await db.SaveChangesAsync(cancellationToken);
        foreach (var item in createdItems)
        {
            metrics.FeedbackCreated(item.IsAnonymous);
        }

        var itemIds = createdItems.Select(item => item.Id).ToList();
        var savedItems = await db.FeedbackItems
            .AsNoTracking()
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .Where(f => itemIds.Contains(f.Id))
            .ToListAsync(cancellationToken);
        var savedById = savedItems.ToDictionary(item => item.Id);
        var orderedSaved = createdItems
            .Where(item => savedById.ContainsKey(item.Id))
            .Select(item => savedById[item.Id])
            .ToList();
        if (orderedSaved.Count != createdItems.Count)
        {
            return Result<List<FeedbackDto>>.Failure("Feedback could not be loaded after publishing.");
        }

        foreach (var saved in orderedSaved)
        {
            await notifier.FeedbackCreatedAsync(retrospectiveId, saved.ToDto(null), cancellationToken);
        }

        return Result<List<FeedbackDto>>.Success(orderedSaved.Select(f => f.ToDto(participantId)).ToList());
    }

    private static string? ValidateContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return "Draft content is required.";
        }

        return content.Trim().Length > MaxContentLength
            ? $"Draft content must be {MaxContentLength} characters or fewer."
            : null;
    }
}
