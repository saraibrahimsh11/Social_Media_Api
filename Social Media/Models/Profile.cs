using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Social_Media.Models
{
    public class Profile
    {
        [Key]
        public string UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; }

        public string? Bio { get; set; }
        public string? ProfileImageUrl { get; set; }
        public Gender Gender { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public bool IsPrivate { get; set; } = false; // by default account is Public
    }
}
