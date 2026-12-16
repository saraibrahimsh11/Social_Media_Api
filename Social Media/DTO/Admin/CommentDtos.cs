using System.ComponentModel.DataAnnotations;

namespace Social_Media.DTO.Admin
{
    public class CommentCreateDto
    {
        [Required] public string UserId { get; set; } = string.Empty;
        [Required] public int PostId { get; set; }
        [Required, MaxLength(1000)] public string Content { get; set; } = string.Empty;
        public int? ParentCommentId { get; set; }
    }

    public class CommentUpdateDto
    {
        [Required, MaxLength(1000)] public string Content { get; set; } = string.Empty;
    }

    public record CommentDto(int Id, string Content, int PostId, string UserId, string UserName, int? ParentCommentId, int RepliesCount, DateTime CreatedAt);
}
