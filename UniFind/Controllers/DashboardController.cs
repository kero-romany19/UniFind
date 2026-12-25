using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniFind.Data;
using UniFind.Models;
using UniFind.Models.Enums;
using UniFind.ViewModels;

namespace UniFind.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        public DashboardController(ApplicationDbContext context) => _context = context;

        // One URL, two role-specific homepages.
        public async Task<IActionResult> Index()
        {
            var vm = new DashboardViewModel();

            var recentLost = await _context.LostItems.AsNoTracking().Include(i => i.Category)
                .OrderByDescending(i => i.DateReported).Take(4).ToListAsync();
            var recentFound = await _context.FoundItems.AsNoTracking().Include(i => i.Category)
                .OrderByDescending(i => i.DateReported).Take(4).ToListAsync();
            vm.RecentLost = recentLost.Select(i => ItemViewModels.From(i)).ToList();
            vm.RecentFound = recentFound.Select(i => ItemViewModels.From(i)).ToList();

            if (User.IsInRole(AppRoles.Admin))
            {
                vm.PendingReports = await _context.ItemReports.CountAsync(r => r.Status == ReportStatus.Pending);
                vm.LostCount = await _context.LostItems.CountAsync();
                vm.FoundCount = await _context.FoundItems.CountAsync();
                vm.ReturnedCount =
                    await _context.LostItems.CountAsync(i => i.Status == LostItemStatus.Returned) +
                    await _context.FoundItems.CountAsync(i => i.Status == FoundItemStatus.Returned);
                vm.CategoryCount = await _context.Categories.CountAsync();
                vm.UserCount = await _context.Users.CountAsync();
                return View("Admin", vm);
            }

            // Student: counts are limited to the logged-in user's own reports.
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var mine = _context.ItemReports.Where(r => r.UserId == userId && !r.HiddenByUser);
            vm.MyPending = await mine.CountAsync(r => r.Status == ReportStatus.Pending);
            vm.MyApproved = await mine.CountAsync(r => r.Status == ReportStatus.Approved);
            vm.MyRejected = await mine.CountAsync(r => r.Status == ReportStatus.Rejected);
            return View("Student", vm);
        }
        // Admin: every item that was returned to its owner (Lost + Found).
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> ReturnedItems()
        {
            var lost = await _context.LostItems.AsNoTracking().Include(i => i.Category)
                .Where(i => i.Status == LostItemStatus.Returned)
                .OrderByDescending(i => i.DateReported).ToListAsync();
            var found = await _context.FoundItems.AsNoTracking().Include(i => i.Category)
                .Where(i => i.Status == FoundItemStatus.Returned)
                .OrderByDescending(i => i.DateReported).ToListAsync();

            // We reuse the two lists of DashboardViewModel: RecentLost = returned lost, RecentFound = returned found.
            var vm = new DashboardViewModel
            {
                RecentLost = lost.Select(i => ItemViewModels.From(i)).ToList(),
                RecentFound = found.Select(i => ItemViewModels.From(i)).ToList()
            };
            return View(vm);
        }

        // Admin: all registered accounts.
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Accounts()
        {
            var users = await _context.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();

            var adminIds = await (from ur in _context.UserRoles
                                  join r in _context.Roles on ur.RoleId equals r.Id
                                  where r.Name == AppRoles.Admin
                                  select ur.UserId).ToListAsync();

            var reportCounts = await _context.ItemReports.AsNoTracking()
                .GroupBy(r => r.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            var rows = users.Select(u => new AccountRowViewModel
            {
                FullName = u.FullName,
                Email = u.Email ?? "",
                IsAdmin = adminIds.Contains(u.Id),
                ReportCount = reportCounts.TryGetValue(u.Id, out var n) ? n : 0
            }).ToList();

            return View(rows);
        }
    }
}
