using Retro.Application.Retrospectives.Dtos;
using Retro.Domain.Retrospectives.Entities;

namespace Retro.Application.Retrospectives.Mappings;

public static class RetrospectiveColumnMappings
{
    public static RetrospectiveColumnDto ToDto(this RetrospectiveColumn column) => new()
    {
        Id = column.Id,
        Title = column.Title,
        Position = column.Position
    };
}
