using Retro.Application.Common;
using Retro.Application.Retrospectives.Dtos;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Retrospectives.Interfaces;

public interface IRetrospectiveService
{
    Task<Result<RetrospectivePageDto>> ListByTeamAsync(
        Guid userId,
        Guid teamId,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        RetrospectiveStatus? status = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> CreateAsync(Guid userId, Guid teamId, CreateRetrospectiveRequest request, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDetailDto>> GetAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> UpdateAsync(Guid userId, Guid retrospectiveId, UpdateRetrospectiveRequest request, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> StartAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> StartIceBreakerAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> MoveToDiscussionAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveIceBreakerStateDto>> NextIceBreakerTopicAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveIceBreakerStateDto>> NextIceBreakerSpeakerAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> CompleteAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveDto>> SetFeedbackLockedAsync(CallerContext caller, Guid retrospectiveId, bool locked, CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveReviewStateDto>> SetReviewStateAsync(CallerContext caller, Guid retrospectiveId, UpdateReviewStateRequest request, CancellationToken cancellationToken = default);

    Task<Result<List<ParticipantDto>>> GetParticipantsAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<InvitationResponse>> GenerateInvitationAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<bool>> RevokeInvitationAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<JoinRetrospectiveResponse>> JoinAsync(CallerContext caller, Guid retrospectiveId, JoinRetrospectiveRequest request, CancellationToken cancellationToken = default);

    Task<Result<JoinRetrospectiveResponse>> JoinByInvitationAsync(CallerContext caller, string token, JoinRetrospectiveRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> CanAccessAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);
}
