namespace SocialApi.Dtos.Responses;

public record MessageResponse(
    int Id,
    string SenderId,
    string ReceiverId,
    string Content,
    DateTime SentAt,
    bool IsRead);
