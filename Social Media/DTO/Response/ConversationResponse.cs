namespace SocialApi.Dtos.Responses;

public record ConversationResponse(
    string UserId,
    string Username,
    string LastMessage,
    DateTime LastMessageAt,
    int UnreadCount);
