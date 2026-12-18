namespace SocialApi.Dtos.Requests;

/// <summary>Until = null means locked indefinitely.</summary>
public record LockUserRequest(DateTimeOffset? Until);
