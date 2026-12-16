using System.ComponentModel.DataAnnotations;

namespace Social_Media.DTO.Admin
{
    public class PostCreateDto
    {
        [Required] public string UserId { get; set; } = string.Empty;
        [Required] public string ImageUrl { get; set; } = string.Empty;
        [MaxLength(2200)] public string? Caption { get; set; }
    }

    public class PostUpdateDto
    {
        [Required] public string ImageUrl { get; set; } = string.Empty;
        [MaxLength(2200)] public string? Caption { get; set; }
    }

    public record PostDto(int Id, string? Caption, string ImageUrl, string UserId, string UserName, int LikesCount, int CommentsCount, DateTime CreatedAt);
}
