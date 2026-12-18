namespace SocialApi.Dtos.Responses;

public record FollowStatsResponse(string UserId, int Followers, int Following, int PendingRequests);
