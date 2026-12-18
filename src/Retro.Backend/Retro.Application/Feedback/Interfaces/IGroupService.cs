using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;

namespace Retro.Application.Feedback.Interfaces;

public interface IGroupService
{
    Task<Result<FeedbackGroupDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateFeedbackGroupRequest request, CancellationToken cancellationToken = default);

    Task<Result<FeedbackGroupDto>> UpdateAsync(CallerContext caller, Guid groupId, UpdateFeedbackGroupRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid groupId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> AddFeedbackAsync(CallerContext caller, Guid groupId, AddFeedbackToGroupRequest request, CancellationToken cancellationToken = default);

    Task<Result<GroupWithFeedbackResponse>> GroupWithAsync(CallerContext caller, Guid feedbackId, GroupWithFeedbackRequest request, CancellationToken cancellationToken = default);
}
