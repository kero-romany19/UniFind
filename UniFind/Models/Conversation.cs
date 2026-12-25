using System.ComponentModel.DataAnnotations;

namespace UniFind.Models
{
    // A chat between the person looking for an item (Seeker) and the person who found it (Finder).
    public class Conversation
    {
        public int Id { get; set; }

        public int FoundItemId { get; set; }
        public FoundItem? FoundItem { get; set; }

        [Required]
        public string SeekerId { get; set; } = string.Empty;
        public ApplicationUser? Seeker { get; set; }

        [Required]
        public string FinderId { get; set; } = string.Empty;
        public ApplicationUser? Finder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}