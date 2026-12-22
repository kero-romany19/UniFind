using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniFind.Models;
using UniFind.Models.Enums;

namespace UniFind.Data
{
    // Fills the database with demo data. Runs in Development only, and only once.
    public static class SampleDataSeeder
    {
        public const string StudentPassword = "Student12345";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Already seeded? Stop.
            if (await userManager.FindByEmailAsync("student1@unifind.local") != null) return;

            // ---------- Students ----------
            var students = new List<ApplicationUser>();
            var people = new[]
            {
                ("Sara Ahmed", "student1@unifind.local"),
                ("Omar Hassan", "student2@unifind.local"),
                ("Mariam Ali", "student3@unifind.local")
            };
            foreach (var (name, email) in people)
            {
                var user = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, StudentPassword);
                if (!result.Succeeded)
                    throw new InvalidOperationException("Sample data: " + string.Join("; ", result.Errors.Select(e => e.Description)));
                await userManager.AddToRoleAsync(user, AppRoles.User);
                students.Add(user);
            }

            // ---------- Categories (created by DbInitializer) ----------
            var cats = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
            int Cat(string name) => cats.TryGetValue(name, out var id) ? id : cats.Values.First();

            var today = DateTime.Today;

            // ---------- Lost items ----------
            var lost = new List<LostItem>();
            lost.Clear();
            LostItem L(string t, string d, string loc, int daysAgo, string cat, LostItemStatus s) => new()
            {
                Title = t,
                Description = d,
                Location = loc,
                DateLost = today.AddDays(-daysAgo),
                DateReported = DateTime.UtcNow.AddDays(-daysAgo),
                CategoryId = Cat(cat),
                Status = s
            };
            lost.AddRange(new[]
            {
                L("Black leather wallet", "Brown stitching on the edges. Lost somewhere near the reading hall.", "Main library, 2nd floor", 2, "Bags & Wallets", LostItemStatus.Searching),
                L("iPhone with blue case", "Cracked corner on the case. Lock screen is a mountain photo.", "Engineering building, room 204", 3, "Electronics", LostItemStatus.Searching),
                L("Scientific calculator", "Casio calculator with initials written on the back.", "Lecture hall B", 5, "Books & Stationery", LostItemStatus.Searching),
                L("Car keys with red keychain", "Three keys and a small red tag.", "Parking lot A", 1, "Keys", LostItemStatus.Searching),
                L("Grey hoodie", "Medium size, university logo on the chest.", "Cafeteria", 6, "Clothing & Accessories", LostItemStatus.Searching),
                L("Wireless earbuds case", "White charging case, one earbud inside.", "Computer lab 3", 8, "Electronics", LostItemStatus.Returned),
                L("Physics textbook", "Name written inside the cover.", "Science building", 10, "Books & Stationery", LostItemStatus.Returned),
                L("Prescription glasses", "Black frame, in a blue soft case.", "Sports hall", 14, "Clothing & Accessories", LostItemStatus.Closed)
            });

            // ---------- Found items ----------
            FoundItem F(string t, string d, string loc, int daysAgo, string cat, FoundItemStatus s) => new()
            {
                Title = t,
                Description = d,
                Location = loc,
                DateFound = today.AddDays(-daysAgo),
                DateReported = DateTime.UtcNow.AddDays(-daysAgo),
                CategoryId = Cat(cat),
                Status = s
            };
            var found = new List<FoundItem>
            {
                F("Blue backpack", "Contains notebooks and a water bottle.", "Library entrance", 1, "Bags & Wallets", FoundItemStatus.WaitingForOwner),
                F("Student ID card", "University card found on the floor. Handed to the office.", "Cafeteria", 2, "ID & Cards", FoundItemStatus.WaitingForOwner),
                F("Silver watch", "Analog watch with a metal strap.", "Sports hall", 4, "Clothing & Accessories", FoundItemStatus.WaitingForOwner),
                F("USB flash drive", "16 GB, black, with a keyring.", "Computer lab 1", 3, "Electronics", FoundItemStatus.WaitingForOwner),
                F("Set of keys", "Four keys on a metal ring.", "Parking lot B", 5, "Keys", FoundItemStatus.WaitingForOwner),
                F("Umbrella", "Large black umbrella.", "Main gate", 7, "Other", FoundItemStatus.WaitingForOwner),
                F("Notebook with green cover", "Handwritten lecture notes.", "Lecture hall A", 9, "Books & Stationery", FoundItemStatus.Returned),
                F("Black jacket", "Left on a chair after an exam.", "Exam hall", 12, "Clothing & Accessories", FoundItemStatus.Closed)
            };

            context.LostItems.AddRange(lost);
            context.FoundItems.AddRange(found);
            await context.SaveChangesAsync();

            // ---------- Reports ----------
            ItemReport R(ApplicationUser u, ReportType type, string t, string d, string loc, int daysAgo, string cat,
                         ReportStatus s, string? reason = null) => new()
                         {
                             Title = t,
                             Description = d,
                             Location = loc,
                             ReportType = type,
                             OccurrenceDate = today.AddDays(-daysAgo),
                             SubmittedAt = DateTime.UtcNow.AddDays(-daysAgo),
                             CategoryId = Cat(cat),
                             UserId = u.Id,
                             Status = s,
                             RejectionReason = reason,
                             ReviewedAt = s == ReportStatus.Pending ? null : DateTime.UtcNow.AddDays(-daysAgo + 1)
                         };
            context.ItemReports.AddRange(
                R(students[0], ReportType.Lost, "Green water bottle", "Metal bottle with a dent near the bottom.", "Gym", 1, "Other", ReportStatus.Pending),
                R(students[1], ReportType.Found, "Black headphones", "Over-ear headphones found on a desk.", "Library, 1st floor", 1, "Electronics", ReportStatus.Pending),
                R(students[2], ReportType.Lost, "Blue folder with notes", "Contains printed slides and a pen.", "Lecture hall C", 2, "Books & Stationery", ReportStatus.Pending),
                R(students[1], ReportType.Lost, "Brand new laptop", "Please send it to my email.", "Unknown", 3, "Electronics", ReportStatus.Rejected,
                  "The description is too vague. Please add the place, the date and a clear detail about the item."),
                R(students[0], ReportType.Found, "Silver watch", "Analog watch with a metal strap.", "Sports hall", 4, "Clothing & Accessories", ReportStatus.Approved),
                R(students[2], ReportType.Lost, "Car keys with red keychain", "Three keys and a small red tag.", "Parking lot A", 1, "Keys", ReportStatus.Approved)
            );

            // ---------- One claim and one finder report ----------
            var claimedItem = found.First(f => f.Title == "Blue backpack");
            context.ItemClaims.Add(new ItemClaim
            {
                FoundItemId = claimedItem.Id,
                UserId = students[1].Id,
                Message = "It is mine. There is a pink pencil case in the front pocket and my name is on the notebook inside."
            });

            var leadItem = lost.First(l => l.Title == "iPhone with blue case");
            context.LostItemLeads.Add(new LostItemLead
            {
                LostItemId = leadItem.Id,
                UserId = students[2].Id,
                ContactInfo = "student3@unifind.local",
                Message = "I found a phone like this near room 204 yesterday afternoon and left it at the security desk."
            });

            await context.SaveChangesAsync();
        }
    }
}