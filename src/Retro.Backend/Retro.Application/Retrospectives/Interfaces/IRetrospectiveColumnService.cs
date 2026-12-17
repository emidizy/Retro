using Retro.Application.Common;
using Retro.Application.Retrospectives.Dtos;

namespace Retro.Application.Retrospectives.Interfaces;

public interface IRetrospectiveColumnService
{
    Task<Result<RetrospectiveColumnDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateColumnRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveColumnDto>> RenameAsync(
        CallerContext caller,
        Guid columnId,
        UpdateColumnRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(
        CallerContext caller,
        Guid columnId,
        CancellationToken cancellationToken = default);

    Task<Result<List<RetrospectiveColumnDto>>> ReorderAsync(
        CallerContext caller,
        Guid retrospectiveId,
        ReorderColumnsRequest request,
        CancellationToken cancellationToken = default);
}
