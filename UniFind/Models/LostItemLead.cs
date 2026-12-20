using System.ComponentModel.DataAnnotations;

namespace UniFind.Models
{
    // Someone saying "I found this lost item", with their contact details for the admin.
    public class LostItemLead
    {
        public int Id { get; set; }

        public int LostItemId { get; set; }
        public LostItem? LostItem { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required, StringLength(150)]
        public string ContactInfo { get; set; } = string.Empty;   // phone or email

        [Required, StringLength(500)]
        public string Message { get; set; } = string.Empty;       // where/when it was found

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}