using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;

namespace Retro.Application.Feedback.Interfaces;

public interface IFeedbackService
{
    Task<Result<List<FeedbackDto>>> GetFeedbackAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> UpdateAsync(CallerContext caller, Guid feedbackId, UpdateFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> MoveAsync(CallerContext caller, Guid feedbackId, MoveFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> SetPrivacyAsync(CallerContext caller, Guid feedbackId, SetFeedbackPrivacyRequest request, CancellationToken cancellationToken = default);
}
