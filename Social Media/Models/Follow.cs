using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    [PrimaryKey(nameof(FollowerId) , nameof(FollowingId))]
    public class Follow
    {
        public string FollowerId { get; set; }
        [ForeignKey(nameof(FollowerId))]
        public ApplicationUser Follower { get; set; }

        public string FollowingId { get; set; }
        [ForeignKey(nameof(FollowingId))]
        public ApplicationUser Following { get; set; }

        public FollowStatus Status { get; set; } = FollowStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
