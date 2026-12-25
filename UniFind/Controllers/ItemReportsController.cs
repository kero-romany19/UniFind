using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UniFind.Data;
using UniFind.Models;
using UniFind.Models.Enums;
using UniFind.Services;
using UniFind.ViewModels;

namespace UniFind.Controllers
{
    [Authorize]
    public class ItemReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ImageService _images;

        public ItemReportsController(ApplicationDbContext context, ImageService images)
        {
            _context = context;
            _images = images;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // =====================  STUDENT: submit a report  =====================
        [HttpGet]
        public async Task<IActionResult> ReportLost()
            => View("Report", await BuildFormAsync(new ReportFormViewModel
            { ReportType = ReportType.Lost, OccurrenceDate = DateTime.Today }));

        [HttpGet]
        public async Task<IActionResult> ReportFound()
            => View("Report", await BuildFormAsync(new ReportFormViewModel
            { ReportType = ReportType.Found, OccurrenceDate = DateTime.Today }));

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> ReportLost(ReportFormViewModel model) => SubmitAsync(model, ReportType.Lost);

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> ReportFound(ReportFormViewModel model) => SubmitAsync(model, ReportType.Found);

        private async Task<IActionResult> SubmitAsync(ReportFormViewModel model, ReportType type)
        {
            model.ReportType = type; // set by the server, never trusted from the form

            if (model.OccurrenceDate.HasValue)
            {
                if (model.OccurrenceDate.Value.Date > DateTime.Today)
                    ModelState.AddModelError(nameof(model.OccurrenceDate), "The date cannot be in the future.");
                else if (model.OccurrenceDate.Value.Year < 2000)
                    ModelState.AddModelError(nameof(model.OccurrenceDate), "Please enter a valid date.");
            }
            if (model.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");

            string? fileName = null;
            if (ModelState.IsValid && model.Image != null)
            {
                // Pending images are stored PRIVATELY until an Admin approves the report.
                var (name, error) = await _images.SavePrivateAsync(model.Image);
                if (name == null) ModelState.AddModelError(nameof(model.Image), error!);
                fileName = name;
            }
            if (!ModelState.IsValid) return View("Report", await BuildFormAsync(model));

            _context.ItemReports.Add(new ItemReport
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Location = model.Location.Trim(),
                CategoryId = model.CategoryId!.Value,
                OccurrenceDate = model.OccurrenceDate!.Value,
                ReportType = type,
                Status = ReportStatus.Pending,
                SubmittedAt = DateTime.UtcNow,
                UserId = CurrentUserId,
                ImagePath = fileName
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Report submitted. An admin will review it before it is published.";
            return RedirectToAction(nameof(MyReports));
        }

        // =====================  STUDENT: my reports  =====================
        public async Task<IActionResult> MyReports()
        {
            // The WHERE on UserId is what keeps a student from seeing anyone else's reports.
            var reports = await _context.ItemReports.AsNoTracking()
                .Include(r => r.Category)
                .Where(r => r.UserId == CurrentUserId && !r.HiddenByUser)
                .OrderByDescending(r => r.SubmittedAt)
                .ToListAsync();
            return View(reports);

        }
        // Student removes a report from their own history.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            // The UserId condition guarantees a student can only touch their own reports.
            var report = await _context.ItemReports.FirstOrDefaultAsync(r => r.Id == id && r.UserId == CurrentUserId);
            if (report == null) return NotFound();

            if (report.Status == ReportStatus.Pending)
            {
                // Withdraw: nobody reviewed it yet, so it is deleted completely, photo included.
                var image = report.ImagePath;
                _context.ItemReports.Remove(report);
                await _context.SaveChangesAsync();
                _images.DeletePrivate(image);
                TempData["Success"] = "Your report was withdrawn.";
            }
            else
            {
                // Already reviewed: only hide it from the student's history. The admin keeps the record,
                // and a published item is not affected.
                report.HiddenByUser = true;
                await _context.SaveChangesAsync();
                TempData["Success"] = "The report was removed from your history.";
            }

            return RedirectToAction(nameof(MyReports));
        }

        // Owner or Admin only. Others get 404 so the report's existence is not revealed.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var report = await _context.ItemReports.AsNoTracking()
                .Include(r => r.Category).Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (report == null) return NotFound();
            if (report.UserId != CurrentUserId && !User.IsInRole(AppRoles.Admin)) return NotFound();
            if (report.HiddenByUser && !User.IsInRole(AppRoles.Admin)) return NotFound();
            return View(report);
        }

        // Serves a PRIVATE report image to its owner or an Admin.
        public async Task<IActionResult> Image(int id)
        {
            var report = await _context.ItemReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (report == null || report.ImagePath == null) return NotFound();
            if (report.UserId != CurrentUserId && !User.IsInRole(AppRoles.Admin)) return NotFound();

            var path = _images.GetPrivatePath(report.ImagePath);
            if (path == null) return NotFound();
            return PhysicalFile(path, ImageService.ContentTypeFor(path));
        }

        // =====================  ADMIN: moderation  =====================
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Manage(string? status = "Pending")
        {
            var query = _context.ItemReports.AsNoTracking()
                .Include(r => r.Category).Include(r => r.User).AsQueryable();

            if (Enum.TryParse<ReportStatus>(status, true, out var parsed) && Enum.IsDefined(parsed))
                query = query.Where(r => r.Status == parsed);
            else
                status = "All";

            ViewData["Filter"] = status;
            return View(await query.OrderByDescending(r => r.SubmittedAt).ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Approve(int id)
        {
            var report = await _context.ItemReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (report == null) return NotFound();
            if (report.Status != ReportStatus.Pending)
            {
                TempData["Error"] = "This report has already been reviewed.";
                return RedirectToAction(nameof(Manage));
            }

            var publicImage = _images.CopyPrivateToPublic(report.ImagePath);
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Step 1: "claim" the report. The WHERE ... Status = Pending guarantees that if the
                // Approve button is clicked twice, only ONE request can succeed (no duplicates).
                var claimed = await _context.ItemReports
                    .Where(r => r.Id == id && r.Status == ReportStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.Status, ReportStatus.Approved)
                        .SetProperty(r => r.ReviewedAt, (DateTime?)DateTime.UtcNow)
                        .SetProperty(r => r.ReviewedBy, CurrentUserId));

                if (claimed == 0)
                {
                    await transaction.RollbackAsync();
                    _images.DeletePublic(publicImage);
                    TempData["Error"] = "This report has already been reviewed.";
                    return RedirectToAction(nameof(Manage));
                }

                // Step 2: create the published record in the correct table.
                if (report.ReportType == ReportType.Lost)
                {
                    _context.LostItems.Add(new LostItem
                    {
                        Title = report.Title,
                        Description = report.Description,
                        Location = report.Location,
                        CategoryId = report.CategoryId,
                        DateLost = report.OccurrenceDate,
                        DateReported = DateTime.UtcNow,
                        ImagePath = publicImage,
                        Status = LostItemStatus.Searching
                    });
                }
                else
                {
                    _context.FoundItems.Add(new FoundItem
                    {
                        Title = report.Title,
                        Description = report.Description,
                        Location = report.Location,
                        CategoryId = report.CategoryId,
                        ReporterId = report.UserId,
                        DateFound = report.OccurrenceDate,
                        DateReported = DateTime.UtcNow,
                        ImagePath = publicImage,
                        Status = FoundItemStatus.WaitingForOwner,
                    });
                }
                await _context.SaveChangesAsync();

                // Both steps succeed together or not at all.
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                _images.DeletePublic(publicImage);
                TempData["Error"] = "Could not approve the report. Nothing was changed. Please try again.";
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Success"] = "Report approved and published.";
            return RedirectToAction(nameof(Manage));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            var report = await _context.ItemReports.FirstOrDefaultAsync(r => r.Id == id);
            if (report == null) return NotFound();
            if (report.Status != ReportStatus.Pending)
            {
                TempData["Error"] = "This report has already been reviewed.";
                return RedirectToAction(nameof(Manage));
            }

            reason = reason?.Trim();
            if (reason != null && reason.Length > 300)
            {
                TempData["Error"] = "The rejection reason must be 300 characters or fewer.";
                return RedirectToAction(nameof(Details), new { id });
            }

            report.Status = ReportStatus.Rejected;
            report.RejectionReason = string.IsNullOrEmpty(reason) ? null : reason;
            report.ReviewedAt = DateTime.UtcNow;
            report.ReviewedBy = CurrentUserId;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Report rejected.";
            return RedirectToAction(nameof(Manage));
        }

        // ---------- helpers ----------
        private async Task<ReportFormViewModel> BuildFormAsync(ReportFormViewModel vm)
        {
            vm.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();
            return vm;
        }
    }
}
