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
    // Any logged-in user may browse; only Admin may create, edit or delete.
    [Authorize]
    public class FoundItemsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ImageService _images;

        public FoundItemsController(ApplicationDbContext context, ImageService images)
        {
            _context = context;
            _images = images;
        }

        // ---------- READ (Admin + User) ----------
        public async Task<IActionResult> Index(string? search, int? categoryId, string? status)
        {
            var query = _context.FoundItems.AsNoTracking().Include(i => i.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(i => i.Title.Contains(search)
                                      || i.Description.Contains(search)
                                      || i.Location.Contains(search));
            }
            if (categoryId.HasValue)
                query = query.Where(i => i.CategoryId == categoryId.Value);
            if (Enum.TryParse<FoundItemStatus>(status, true, out var parsed) && Enum.IsDefined(parsed))
                query = query.Where(i => i.Status == parsed);

            var items = await query.OrderByDescending(i => i.DateReported).ToListAsync();

            var vm = new ItemListViewModel
            {
                IsLost = false,
                Items = items.Select(i => ItemViewModels.From(i)).ToList(),
                Categories = await GetCategoryOptionsAsync(),
                StatusOptions = GetStatusOptions(),
                Search = search,
                CategoryId = categoryId,
                Status = status
            };
            return View("ItemIndex", vm);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var item = await _context.FoundItems.AsNoTracking().Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (item == null) return NotFound();
            return View("ItemDetails", ItemViewModels.From(item));
        }

        // ---------- CREATE (Admin) ----------
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create() => View("ItemForm", await BuildFormAsync());

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create(ItemFormViewModel model)
        {
            await ValidateExtraRulesAsync(model);

            string? imagePath = null;
            if (ModelState.IsValid && model.Image != null)
            {
                var (path, error) = await _images.SavePublicAsync(model.Image);
                if (path == null) ModelState.AddModelError(nameof(model.Image), error!);
                imagePath = path;
            }
            if (!ModelState.IsValid) return View("ItemForm", await BuildFormAsync(model));

            _context.FoundItems.Add(new FoundItem
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Location = model.Location.Trim(),
                CategoryId = model.CategoryId!.Value,
                DateFound = model.ItemDate!.Value,
                DateReported = DateTime.UtcNow,
                Status = Enum.Parse<FoundItemStatus>(model.Status),
                ImagePath = imagePath
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Item created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- UPDATE (Admin) ----------
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var item = await _context.FoundItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
            if (item == null) return NotFound();

            var vm = new ItemFormViewModel
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                Location = item.Location,
                CategoryId = item.CategoryId,
                ItemDate = item.DateFound,
                Status = item.Status.ToString(),
                ExistingImagePath = item.ImagePath
            };
            return View("ItemForm", await BuildFormAsync(vm));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(int id, ItemFormViewModel model)
        {
            if (id != model.Id) return NotFound();

            // Load the real record from the database; never trust posted values for what we do not edit.
            var item = await _context.FoundItems.FirstOrDefaultAsync(i => i.Id == id);
            if (item == null) return NotFound();

            await ValidateExtraRulesAsync(model);

            string? newImagePath = null;
            if (ModelState.IsValid && model.Image != null)
            {
                var (path, error) = await _images.SavePublicAsync(model.Image);
                if (path == null) ModelState.AddModelError(nameof(model.Image), error!);
                newImagePath = path;
            }
            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = item.ImagePath;
                return View("ItemForm", await BuildFormAsync(model));
            }

            var oldImagePath = item.ImagePath;
            item.Title = model.Title.Trim();
            item.Description = model.Description.Trim();
            item.Location = model.Location.Trim();
            item.CategoryId = model.CategoryId!.Value;
            item.DateFound = model.ItemDate!.Value;
            item.Status = Enum.Parse<FoundItemStatus>(model.Status);
            if (newImagePath != null) item.ImagePath = newImagePath;

            await _context.SaveChangesAsync();
            if (newImagePath != null) _images.DeletePublic(oldImagePath); // remove the replaced photo

            TempData["Success"] = "Item updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE (Admin) ----------
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var item = await _context.FoundItems.AsNoTracking().Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.Id == id);
            if (item == null) return NotFound();
            return View("ItemDelete", ItemViewModels.From(item));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.FoundItems.FindAsync(id);
            if (item == null)
            {
                TempData["Error"] = "That item no longer exists.";
                return RedirectToAction(nameof(Index));
            }

            _context.FoundItems.Remove(item);
            await _context.SaveChangesAsync();
            _images.DeletePublic(item.ImagePath);

            TempData["Success"] = "Item deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------
        private async Task ValidateExtraRulesAsync(ItemFormViewModel model)
        {
            if (model.ItemDate.HasValue)
            {
                if (model.ItemDate.Value.Date > DateTime.Today)
                    ModelState.AddModelError(nameof(model.ItemDate), "The date cannot be in the future.");
                else if (model.ItemDate.Value.Year < 2000)
                    ModelState.AddModelError(nameof(model.ItemDate), "Please enter a valid date.");
            }
            if (!Enum.TryParse<FoundItemStatus>(model.Status, out var s) || !Enum.IsDefined(s))
                ModelState.AddModelError(nameof(model.Status), "Please choose a valid status.");
            if (model.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");
        }

        private async Task<ItemFormViewModel> BuildFormAsync(ItemFormViewModel? vm = null)
        {
            vm ??= new ItemFormViewModel { ItemDate = DateTime.Today, Status = nameof(FoundItemStatus.WaitingForOwner) };
            vm.IsLost = false;
            vm.Categories = await GetCategoryOptionsAsync();
            vm.StatusOptions = GetStatusOptions();
            return vm;
        }

        private async Task<List<SelectListItem>> GetCategoryOptionsAsync()
            => await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();

        private static List<SelectListItem> GetStatusOptions()
            => Enum.GetNames<FoundItemStatus>()
                .Select(n => new SelectListItem(ItemViewModels.Humanize(n), n)).ToList();
    }
}
