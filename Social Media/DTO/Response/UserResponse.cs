using Social_Media.Enums;
using Social_Media.Models;

namespace SocialApi.Dtos.Responses;

public record UserResponse(
    string Id,
    string UserName,
    string Email,
    string FullName,
    string? Bio,
    string? ProfileImageUrl,
    Gender Gender,
    DateOnly DateOfBirth,
    bool IsPrivate,
    bool IsLocked,
    DateTimeOffset? LockoutEnd,
    DateTime CreatedAt);
