using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using UniFind.Models;

namespace UniFind.ViewModels
{
    // One published item (Lost OR Found) as shown on cards and details pages.
    public class ItemViewModels
    {
        public int Id { get; set; }
        public string? ReporterId { get; set; }
        public bool IsLost { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime ItemDate { get; set; }
        public DateTime DateReported { get; set; }
        public string? ImagePath { get; set; }
        public string Status { get; set; } = string.Empty;

        public string ControllerName => IsLost ? "LostItems" : "FoundItems";
        public string StatusLabel => Humanize(Status);
        public string DateLabel => IsLost ? "Date lost" : "Date found";

        // "WaitingForOwner" -> "Waiting For Owner"
        public static string Humanize(string text) => Regex.Replace(text, "(?<!^)([A-Z])", " $1");

        public static ItemViewModels From(LostItem i) => new()
        {
            Id = i.Id,
            IsLost = true,
            Title = i.Title,
            Description = i.Description,
            Location = i.Location,
            CategoryId = i.CategoryId,
            CategoryName = i.Category?.Name ?? "Uncategorised",
            ItemDate = i.DateLost,
            DateReported = i.DateReported,
            ImagePath = i.ImagePath,
            Status = i.Status.ToString()
        };

        public static ItemViewModels From(FoundItem i) => new()
        {
            Id = i.Id,
            ReporterId = i.ReporterId,
            IsLost = false,
            Title = i.Title,
            Description = i.Description,
            Location = i.Location,
            CategoryId = i.CategoryId,
            CategoryName = i.Category?.Name ?? "Uncategorised",
            ItemDate = i.DateFound,
            DateReported = i.DateReported,
            ImagePath = i.ImagePath,
            Status = i.Status.ToString(),
        };
    }

    // The listing page: items + the filter controls.
    public class ItemListViewModel
    {
        public bool IsLost { get; set; }
        public List<ItemViewModels> Items { get; set; } = new();

        [ValidateNever] public List<SelectListItem> Categories { get; set; } = new();
        [ValidateNever] public List<SelectListItem> StatusOptions { get; set; } = new();

        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string? Status { get; set; }

        public string Title => IsLost ? "Lost Items" : "Found Items";
        public string ControllerName => IsLost ? "LostItems" : "FoundItems";
    }

    // The Admin create/edit form (shared by Lost and Found).
    public class ItemFormViewModel
    {
        public int Id { get; set; }
        public bool IsLost { get; set; }

        [Required(ErrorMessage = "Please enter a title."), StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a description."), StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a category."), Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Please enter the location."), StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the date."), DataType(DataType.Date)]
        public DateTime? ItemDate { get; set; }

        [Required(ErrorMessage = "Please choose a status.")]
        public string Status { get; set; } = string.Empty;

        [Display(Name = "Photo (optional)")]
        public IFormFile? Image { get; set; }

        public string? ExistingImagePath { get; set; }

        [ValidateNever] public List<SelectListItem> Categories { get; set; } = new();
        [ValidateNever] public List<SelectListItem> StatusOptions { get; set; } = new();

        public string ControllerName => IsLost ? "LostItems" : "FoundItems";
        public string DateLabel => IsLost ? "Date lost" : "Date found";
    }
}
