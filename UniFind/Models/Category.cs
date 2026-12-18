using System.ComponentModel.DataAnnotations;

namespace UniFind.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required, StringLength(60)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        // Navigation properties: EF uses these to understand the 1-to-many relationships.
        public ICollection<LostItem> LostItems { get; set; } = new List<LostItem>();
        public ICollection<FoundItem> FoundItems { get; set; } = new List<FoundItem>();
        public ICollection<ItemReport> ItemReports { get; set; } = new List<ItemReport>();
    }
}