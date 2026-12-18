using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniFind.Data;
using UniFind.Models;

namespace UniFind.Controllers
{
    // Every action in this controller is Admin-only.
    [Authorize(Roles = AppRoles.Admin)]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CategoriesController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories.AsNoTracking()
                .Include(c => c.LostItems).Include(c => c.FoundItems).Include(c => c.ItemReports)
                .OrderBy(c => c.Name).ToListAsync();
            return View(categories);
        }

        public IActionResult Create() => View(new Category());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description")] Category model)
        {
            model.Name = model.Name?.Trim() ?? string.Empty;
            if (await _context.Categories.AnyAsync(c => c.Name == model.Name))
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            if (!ModelState.IsValid) return View(model);

            _context.Categories.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Category created.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Category model)
        {
            if (id != model.Id) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            model.Name = model.Name?.Trim() ?? string.Empty;
            if (await _context.Categories.AnyAsync(c => c.Name == model.Name && c.Id != id))
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            if (!ModelState.IsValid) return View(model);

            category.Name = model.Name;
            category.Description = model.Description;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Category updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.AsNoTracking()
                .Include(c => c.LostItems).Include(c => c.FoundItems).Include(c => c.ItemReports)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                TempData["Error"] = "That category no longer exists.";
                return RedirectToAction(nameof(Index));
            }

            var inUse = await _context.LostItems.AnyAsync(i => i.CategoryId == id)
                     || await _context.FoundItems.AnyAsync(i => i.CategoryId == id)
                     || await _context.ItemReports.AnyAsync(r => r.CategoryId == id);
            if (inUse)
            {
                TempData["Error"] = "This category is still used by items or reports, so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Category deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
