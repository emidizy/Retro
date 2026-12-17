using Retro.Application.Identity.Dtos;
using Retro.Domain.Identity.Entities;

namespace Retro.Application.Identity.Mappings;

public static class UserMappings
{
    public static UserProfileDto ToProfileDto(this User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        ProfileImageUrl = user.ProfileImageUrl
    };
}
