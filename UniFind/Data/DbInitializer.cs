using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniFind.Models;

namespace UniFind.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var config = services.GetRequiredService<IConfiguration>();

            await context.Database.MigrateAsync();

            // 1. Roles
            foreach (var roleName in new[] { AppRoles.Admin, AppRoles.User })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    await roleManager.CreateAsync(new IdentityRole(roleName));
            }

            // 2. Admin account (credentials come from User Secrets)
            var email = config["SeedAdmin:Email"];
            var password = config["SeedAdmin:Password"];
            var fullName = config["SeedAdmin:FullName"] ?? "Administrator";

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException(
                    "SeedAdmin:Email and SeedAdmin:Password are missing. Add them to User Secrets.");

            var admin = await userManager.FindByEmailAsync(email);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Could not create Admin: {errors}");
                }
            }
            if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);

            // 3. Starter categories (only when the table is empty)
            if (!await context.Categories.AnyAsync())
            {
                context.Categories.AddRange(
                    new Category { Name = "Electronics", Description = "Phones, laptops, chargers, earbuds" },
                    new Category { Name = "Books & Stationery", Description = "Textbooks, notebooks, pens, calculators" },
                    new Category { Name = "ID & Cards", Description = "University cards, bank cards, licences" },
                    new Category { Name = "Keys", Description = "Keys, key rings, access cards" },
                    new Category { Name = "Bags & Wallets", Description = "Backpacks, handbags, wallets" },
                    new Category { Name = "Clothing & Accessories", Description = "Jackets, glasses, watches, jewellery" },
                    new Category { Name = "Other", Description = "Anything that does not fit above" });
                await context.SaveChangesAsync();
            }
        }
    }
}
