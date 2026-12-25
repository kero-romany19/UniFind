using System.ComponentModel.DataAnnotations;
using UniFind.Models.Enums;

namespace UniFind.Models
{
    // A student's submission. It is NOT public until an Admin approves it.
    public class ItemReport
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        public ReportType ReportType { get; set; }

        [Required, StringLength(150)]
        public string Location { get; set; } = string.Empty;

        // Date lost OR date found, depending on ReportType.
        [DataType(DataType.Date)]
        public DateTime OccurrenceDate { get; set; }

        public string? ImagePath { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public ReportStatus Status { get; set; } = ReportStatus.Pending;

        [StringLength(300)]
        public string? RejectionReason { get; set; }

        public DateTime? ReviewedAt { get; set; }
        public string? ReviewedBy { get; set; }   // Admin's user Id

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // The student who submitted it. Used to restrict "My Reports".
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        // True when the student removed this reviewed report from their own history. The admin still sees it.
        public bool HiddenByUser { get; set; }
    }
}