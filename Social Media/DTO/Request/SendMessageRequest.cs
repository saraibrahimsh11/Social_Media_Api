using System.ComponentModel.DataAnnotations;

namespace SocialApi.Dtos.Requests;

public record SendMessageRequest(
    [Required] string SenderId,
    [Required] string ReceiverId,
    [Required, StringLength(4000, MinimumLength = 1)] string Content);
