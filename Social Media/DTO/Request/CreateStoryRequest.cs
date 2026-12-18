using System.ComponentModel.DataAnnotations;

namespace SocialApi.Dtos.Requests;

public record CreateStoryRequest(
    [Required] string UserId,
    [Required, StringLength(1000)] string MediaUrl,
    [StringLength(2000)] string? Caption,
    [Range(1, 168)] int? DurationHours);
