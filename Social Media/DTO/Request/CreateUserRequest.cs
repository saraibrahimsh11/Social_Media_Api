using System.ComponentModel.DataAnnotations;
using Social_Media.Enums;
using Social_Media.Models;

namespace SocialApi.Dtos.Requests;

public record CreateUserRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, StringLength(100)] string FullName,
    Gender Gender,
    DateOnly DateOfBirth,
    string? Bio,
    bool IsPrivate = false);
