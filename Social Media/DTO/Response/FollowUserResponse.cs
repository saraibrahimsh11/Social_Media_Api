namespace SocialApi.Dtos.Responses;

public record FollowUserResponse(
    string Id,
    string UserName,
    string FullName,
    string? ProfileImageUrl,
    string Status,
    DateTime FollowedAt);
