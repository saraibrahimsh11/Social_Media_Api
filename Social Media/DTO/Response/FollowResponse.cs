namespace SocialApi.Dtos.Responses;

/// <summary>Status is "Pending" or "Accepted" (as text).</summary>
public record FollowResponse(string FollowerId, string FollowingId, string Status, DateTime CreatedAt);
