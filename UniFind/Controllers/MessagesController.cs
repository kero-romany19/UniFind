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
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public MessagesController(ApplicationDbContext context) => _context = context;

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // The list of my conversations (Admin sees all of them).
        public async Task<IActionResult> Inbox()
        {
            var me = CurrentUserId;
            var query = _context.Conversations.AsNoTracking()
                .Include(c => c.FoundItem).Include(c => c.Seeker).Include(c => c.Finder)
                .AsQueryable();

            if (!User.IsInRole(AppRoles.Admin))
                query = query.Where(c => c.SeekerId == me || c.FinderId == me);

            var conversations = await query.OrderByDescending(c => c.LastMessageAt).ToListAsync();

            // Unread messages sent TO me, counted per conversation.
            ViewBag.Unread = await _context.Messages.AsNoTracking()
                .Where(m => !m.IsRead && m.SenderId != me &&
                            (m.Conversation!.SeekerId == me || m.Conversation.FinderId == me))
                .GroupBy(m => m.ConversationId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Count);

            return View(conversations);
        }

        // The person looking for the item sends the first message from the item's page.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int foundItemId, string? text)
        {
            var item = await _context.FoundItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == foundItemId);
            if (item == null) return NotFound();

            var me = CurrentUserId;

            IActionResult BackToItem(string kind, string msg)
            {
                TempData[kind] = msg;
                return RedirectToAction("Details", "FoundItems", new { id = foundItemId });
            }

            if (User.IsInRole(AppRoles.Admin))
                return BackToItem("Error", "Admins cannot start conversations.");
            if (string.IsNullOrEmpty(item.ReporterId))
                return BackToItem("Error", "The finder of this item is not available. Please use \"This item is mine\" to contact the admin.");
            if (item.ReporterId == me)
                return BackToItem("Error", "You cannot message yourself.");
            if (item.Status != FoundItemStatus.WaitingForOwner)
                return BackToItem("Error", "This item is no longer waiting for its owner.");

            text = text?.Trim();
            if (string.IsNullOrEmpty(text) || text.Length > 1000)
                return BackToItem("Error", "Please write a message (up to 1000 characters).");

            // Reuse the existing conversation if there is one.
            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c => c.FoundItemId == foundItemId && c.SeekerId == me);
            if (conversation == null)
            {
                conversation = new Conversation { FoundItemId = foundItemId, SeekerId = me, FinderId = item.ReporterId };
                _context.Conversations.Add(conversation);
            }

            conversation.LastMessageAt = DateTime.UtcNow;
            conversation.Messages.Add(new Message { SenderId = me, Text = text });
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Chat), new { id = conversation.Id });
        }

        // Open a conversation. Only the two people in it, or an Admin (read-only).
        public async Task<IActionResult> Chat(int id)
        {
            var me = CurrentUserId;
            var conversation = await _context.Conversations.AsNoTracking()
                .Include(c => c.FoundItem).Include(c => c.Seeker).Include(c => c.Finder)
                .Include(c => c.Messages.OrderBy(m => m.SentAt))
                .FirstOrDefaultAsync(c => c.Id == id);
            if (conversation == null) return NotFound();

            var isParticipant = conversation.SeekerId == me || conversation.FinderId == me;
            if (!isParticipant && !User.IsInRole(AppRoles.Admin)) return NotFound();

            // Opening the chat marks the other person's messages as read.
            if (isParticipant)
            {
                await _context.Messages
                    .Where(m => m.ConversationId == id && !m.IsRead && m.SenderId != me)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
            }

            return View(conversation);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string? text)
        {
            var me = CurrentUserId;
            var conversation = await _context.Conversations
                .Include(c => c.FoundItem).FirstOrDefaultAsync(c => c.Id == id);
            if (conversation == null) return NotFound();

            // Only the two participants can write. An Admin can only read.
            if (conversation.SeekerId != me && conversation.FinderId != me) return NotFound();

            if (conversation.FoundItem?.Status != FoundItemStatus.WaitingForOwner)
            {
                TempData["Error"] = "This conversation is closed because the item is no longer waiting for its owner.";
                return RedirectToAction(nameof(Chat), new { id });
            }

            text = text?.Trim();
            if (string.IsNullOrEmpty(text) || text.Length > 1000)
            {
                TempData["Error"] = "Please write a message (up to 1000 characters).";
                return RedirectToAction(nameof(Chat), new { id });
            }

            conversation.LastMessageAt = DateTime.UtcNow;
            conversation.Messages.Add(new Message { SenderId = me, Text = text });
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Chat), new { id });
        }
    }
}