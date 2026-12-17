namespace Retro.Application.Identity.Models;

public sealed record GoogleUserInfo(string Subject, string Email, string Name, string? PictureUrl);
