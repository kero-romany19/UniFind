using System.ComponentModel.DataAnnotations;
using UniFind.Models.Enums;

namespace UniFind.Models
{
    public class FoundItem
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [DataType(DataType.Date), Display(Name = "Date Found")]
        public DateTime DateFound { get; set; }

        public DateTime DateReported { get; set; } = DateTime.UtcNow;

        public string? ImagePath { get; set; }

        public FoundItemStatus Status { get; set; } = FoundItemStatus.WaitingForOwner;

        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
        // The student who found the item (set when a report is approved). Null for items the admin created.
        public string? ReporterId { get; set; }
    }
}