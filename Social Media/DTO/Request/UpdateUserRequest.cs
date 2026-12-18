using System.ComponentModel.DataAnnotations;
using Social_Media.Enums;
using Social_Media.Models;

namespace SocialApi.Dtos.Requests;

public record UpdateUserRequest(
    [StringLength(50, MinimumLength = 3)] string? Username,
    [EmailAddress] string? Email,
    [MinLength(6)] string? Password,
    [StringLength(100)] string? FullName,
    string? Bio,
    string? ProfileImageUrl,
    Gender? Gender,
    DateOnly? DateOfBirth,
    bool? IsPrivate);
