using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniFind.Data;
using UniFind.Models;
using UniFind.Models.Enums;

namespace UniFind.Controllers
{
    [Authorize]
    public class ClaimsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ClaimsController(ApplicationDbContext context) => _context = context;

        // Student clicks "This item is mine" and sends a message.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int foundItemId, string? message)
        {
            var item = await _context.FoundItems.FindAsync(foundItemId);
            if (item == null) return NotFound();

            IActionResult Back(string type, string text)
            {
                TempData[type] = text;
                return RedirectToAction("Details", "FoundItems", new { id = foundItemId });
            }

            if (User.IsInRole(AppRoles.Admin))
                return Back("Error", "Admins cannot claim items.");
            if (item.Status != FoundItemStatus.WaitingForOwner)
                return Back("Error", "This item is no longer waiting for its owner.");

            message = message?.Trim();
            if (string.IsNullOrEmpty(message) || message.Length > 500)
                return Back("Error", "Please write a short message (up to 500 characters).");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (await _context.ItemClaims.AnyAsync(c => c.FoundItemId == foundItemId && c.UserId == userId))
                return Back("Error", "You have already sent a claim for this item.");

            _context.ItemClaims.Add(new ItemClaim
            {
                FoundItemId = foundItemId,
                UserId = userId,
                Message = message
            });
            await _context.SaveChangesAsync();

            return Back("Success", "Your claim was sent. An admin will contact you through the university's handover process.");
        }

        // Admin sees all claims.
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Index()
        {
            var claims = await _context.ItemClaims.AsNoTracking()
                .Include(c => c.FoundItem).Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt).ToListAsync();
            return View(claims);
        }
        // Someone found a LOST item and sends their contact info to the admin.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> FoundIt(int lostItemId, string? contactInfo, string? message)
        {
            var item = await _context.LostItems.FindAsync(lostItemId);
            if (item == null) return NotFound();

            IActionResult Back(string type, string text)
            {
                TempData[type] = text;
                return RedirectToAction("Details", "LostItems", new { id = lostItemId });
            }

            if (User.IsInRole(AppRoles.Admin))
                return Back("Error", "Admins cannot send this form.");
            if (item.Status != LostItemStatus.Searching)
                return Back("Error", "This item is no longer being searched for.");

            contactInfo = contactInfo?.Trim();
            message = message?.Trim();
            if (string.IsNullOrEmpty(contactInfo) || contactInfo.Length > 150)
                return Back("Error", "Please enter your phone or email (up to 150 characters).");
            if (string.IsNullOrEmpty(message) || message.Length > 500)
                return Back("Error", "Please tell us where and when you found it (up to 500 characters).");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (await _context.LostItemLeads.AnyAsync(l => l.LostItemId == lostItemId && l.UserId == userId))
                return Back("Error", "You have already sent this information.");

            _context.LostItemLeads.Add(new LostItemLead
            {
                LostItemId = lostItemId,
                UserId = userId,
                ContactInfo = contactInfo,
                Message = message
            });
            await _context.SaveChangesAsync();

            return Back("Success", "Thank you! An admin will contact you and connect you with the owner.");
        }

        // Admin sees everyone who says they found a lost item.
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Leads()
        {
            var leads = await _context.LostItemLeads.AsNoTracking()
                .Include(l => l.LostItem).Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt).ToListAsync();
            return View(leads);
        }
    }
}