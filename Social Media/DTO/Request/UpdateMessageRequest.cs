using System.ComponentModel.DataAnnotations;

namespace SocialApi.Dtos.Requests;

public record UpdateMessageRequest(
    [Required] string SenderId,
    [Required, StringLength(4000, MinimumLength = 1)] string Content);
