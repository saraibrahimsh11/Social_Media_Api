using System.ComponentModel.DataAnnotations;

namespace SocialApi.Dtos.Requests;

public record UpdateStoryRequest(
    [StringLength(1000)] string? MediaUrl,
    [StringLength(2000)] string? Caption);
