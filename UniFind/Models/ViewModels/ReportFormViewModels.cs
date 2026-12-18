using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using UniFind.Models.Enums;

namespace UniFind.ViewModels
{
    // The student "Report Lost Item" / "Report Found Item" form.
    public class ReportFormViewModel
    {
        public ReportType ReportType { get; set; }

        [Required(ErrorMessage = "Please enter a title."), StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please describe the item."), StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a category."), Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Please enter the location."), StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the date."), DataType(DataType.Date)]
        public DateTime? OccurrenceDate { get; set; }

        [Display(Name = "Photo (optional)")]
        public IFormFile? Image { get; set; }

        [ValidateNever] public List<SelectListItem> Categories { get; set; } = new();

        public bool IsLost => ReportType == ReportType.Lost;
        public string DateLabel => IsLost ? "Date lost" : "Date found";
    }

    public class DashboardViewModel
    {
        // Admin
        public int PendingReports { get; set; }
        public int LostCount { get; set; }
        public int FoundCount { get; set; }
        public int ReturnedCount { get; set; }
        public int CategoryCount { get; set; }
        public int UserCount { get; set; }

        // Student
        public int MyPending { get; set; }
        public int MyApproved { get; set; }
        public int MyRejected { get; set; }

        // Both
        public List<ItemViewModels> RecentLost { get; set; } = new();
        public List<ItemViewModels> RecentFound { get; set; } = new();
    }
}
