using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;

namespace Retro.Application.Feedback.Interfaces;

public interface IDraftService
{
    Task<Result<List<FeedbackDraftDto>>> ListAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<FeedbackDraftDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateDraftRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<FeedbackDraftDto>> UpdateAsync(
        CallerContext caller,
        Guid draftId,
        UpdateDraftRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(
        CallerContext caller,
        Guid draftId,
        CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> PublishAsync(
        CallerContext caller,
        Guid draftId,
        CancellationToken cancellationToken = default);

    Task<Result<List<FeedbackDto>>> PublishAllAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);
}
