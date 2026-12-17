using Retro.Application.ActionItems.Dtos;
using Retro.Application.Common;

namespace Retro.Application.ActionItems.Interfaces;

public interface IActionItemService
{
    Task<Result<List<ActionItemDto>>> GetActionsAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<ActionItemDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateActionItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<ActionItemDto>> UpdateAsync(CallerContext caller, Guid actionId, UpdateActionItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid actionId, CancellationToken cancellationToken = default);
}
