using System.ComponentModel.DataAnnotations;

namespace UniFind.Models
{
    // A student saying "this found item is mine".
    public class ItemClaim
    {
        public int Id { get; set; }

        public int FoundItemId { get; set; }
        public FoundItem? FoundItem { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}