namespace SocialApi.Dtos.Responses;

public record StoryResponse(
    int Id,
    string UserId,
    string UserName,
    string MediaUrl,
    string? Caption,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsExpired,
    int ViewsCount);
