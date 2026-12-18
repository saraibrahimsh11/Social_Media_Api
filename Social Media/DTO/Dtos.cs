using System.ComponentModel.DataAnnotations;

namespace SocialApi.Dtos;

// ---------- Users ----------
public record CreateUserDto(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    string? FullName,
    string? Bio);

public record UpdateUserDto(
    [StringLength(50, MinimumLength = 3)] string? Username,
    [EmailAddress] string? Email,
    [MinLength(6)] string? Password,
    string? FullName,
    string? Bio);

public record UserDto(
    int Id, string Username, string Email, string? FullName, string? Bio,
    bool IsLocked, DateTime? LockedAt, string? LockReason, DateTime CreatedAt);

public record LockUserDto(string? Reason);

// ---------- Stories ----------
public record CreateStoryDto(
    [Required] int UserId,
    [StringLength(2000)] string? Content,
    [StringLength(1000)] string? MediaUrl,
    [Range(1, 168)] int? DurationHours);

public record UpdateStoryDto(
    [StringLength(2000)] string? Content,
    [StringLength(1000)] string? MediaUrl);

public record StoryDto(
    int Id, int UserId, string Username, string? Content, string? MediaUrl,
    DateTime CreatedAt, DateTime ExpiresAt, bool IsExpired);

// ---------- Follows ----------
public record FollowUserSummaryDto(int Id, string Username, string? FullName, DateTime FollowedAt);

public record FollowStatsDto(int UserId, int Followers, int Following);

// ---------- Messages ----------
public record SendMessageDto(
    [Required] int SenderId,
    [Required] int ReceiverId,
    [Required, StringLength(4000, MinimumLength = 1)] string Content);

public record UpdateMessageDto(
    [Required] int SenderId,
    [Required, StringLength(4000, MinimumLength = 1)] string Content);

public record MessageDto(
    int Id, int SenderId, int ReceiverId, string Content,
    DateTime SentAt, bool IsRead, DateTime? ReadAt);

public record ConversationDto(int UserId, string Username, string LastMessage, DateTime LastMessageAt, int UnreadCount);
