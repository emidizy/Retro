namespace Retro.Application.Feedback.Dtos;

public sealed class UpdateDraftRequest
{
    public required string Content { get; init; }

    public Guid ColumnId { get; init; }

    public bool IsAnonymous { get; init; }

    public bool IsPrivate { get; init; }
}
