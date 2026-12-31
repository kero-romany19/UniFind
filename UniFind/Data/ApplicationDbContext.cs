using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UniFind.Models;

namespace UniFind.Data
{
    // IdentityDbContext adds all Identity tables (users, roles, ...) for us.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>, IDataProtectionKeyContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<LostItem> LostItems => Set<LostItem>();
        public DbSet<FoundItem> FoundItems => Set<FoundItem>();
        public DbSet<ItemReport> ItemReports => Set<ItemReport>();
        public DbSet<ItemClaim> ItemClaims => Set<ItemClaim>();
        public DbSet<LostItemLead> LostItemLeads => Set<LostItemLead>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<Message> Messages => Set<Message>();
        // Keys that sign login cookies and form tokens, kept across redeploys.
        public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // required for Identity

            // Block deleting a Category that still has items or reports.
            builder.Entity<LostItem>().HasOne(i => i.Category)
                .WithMany(c => c.LostItems).HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<FoundItem>().HasOne(i => i.Category)
                .WithMany(c => c.FoundItems).HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ItemReport>().HasOne(r => r.Category)
                .WithMany(c => c.ItemReports).HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ItemReport>().HasOne(r => r.User)
                .WithMany().HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Store enums as readable text in the database instead of numbers.
            builder.Entity<LostItem>().Property(i => i.Status).HasConversion<string>();
            builder.Entity<FoundItem>().Property(i => i.Status).HasConversion<string>();
            builder.Entity<ItemReport>().Property(r => r.Status).HasConversion<string>();
            builder.Entity<ItemReport>().Property(r => r.ReportType).HasConversion<string>();
            builder.Entity<ItemClaim>().HasOne(c => c.FoundItem)
                .WithMany().HasForeignKey(c => c.FoundItemId)
                .OnDelete(DeleteBehavior.Cascade);   // deleting an item removes its claims

            builder.Entity<ItemClaim>().HasOne(c => c.User)
                .WithMany().HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<LostItemLead>().HasOne(l => l.LostItem)
                .WithMany().HasForeignKey(l => l.LostItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<LostItemLead>().HasOne(l => l.User)
                .WithMany().HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Conversation>().HasOne(c => c.FoundItem)
                .WithMany().HasForeignKey(c => c.FoundItemId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<Conversation>().HasOne(c => c.Seeker)
                .WithMany().HasForeignKey(c => c.SeekerId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Conversation>().HasOne(c => c.Finder)
                .WithMany().HasForeignKey(c => c.FinderId)
                .OnDelete(DeleteBehavior.Restrict);

            // One conversation per person per item.
            builder.Entity<Conversation>().HasIndex(c => new { c.FoundItemId, c.SeekerId }).IsUnique();

            builder.Entity<Message>().HasOne(m => m.Conversation)
                .WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}