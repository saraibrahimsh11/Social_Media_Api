using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    public class Comment
    {
        public int Id { get; set; }

        public string UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; }

        public int PostId { get; set; }
        [ForeignKey(nameof(PostId))]
        public Post Post { get; set; }

        public string Content { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        

        // replies comment => unary relationship
        public int? ParentCommentId { get; set; }

        [ForeignKey(nameof(ParentCommentId))]
        public Comment? ParentComment { get; set; }
        public ICollection<Comment> Replies { get; set; } = new List<Comment>();

    }
}
