using Social_Media.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    public class Post
    {
        public int Id { get; set; }
        public string? Caption { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string IamgeUrl { get; set; }

        public string UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; }


        public ICollection<Like> Likes { get; set; } = new List<Like>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
