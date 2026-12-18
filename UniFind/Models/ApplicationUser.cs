using Microsoft.AspNetCore.Identity;

namespace UniFind.Models
{
    // Extends the built-in Identity user so we can add our own fields.
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}