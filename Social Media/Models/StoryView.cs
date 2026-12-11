using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    [PrimaryKey(nameof(StoryId) , nameof(UserId))]
    public class StoryView
    {
        public int StoryId { get; set; }
        [ForeignKey(nameof(StoryId))]
        public Story Story { get; set; } 
        public string UserId { get; set; } 
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; }
        public DateTime ViewedAt { get; set; } = DateTime.UtcNow;

    }
}
