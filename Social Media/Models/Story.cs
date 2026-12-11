using Social_Media.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    public class Story
    {
        public int Id { get; set; }
        public string MediaUrl { get; set; }
        public string? Caption { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24);

        public string UserId { get; set; } 
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } 

        public ICollection<StoryView> Views { get; set; } = new List<StoryView>();
    }
}
