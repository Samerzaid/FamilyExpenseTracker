using Microsoft.AspNetCore.Identity;

namespace FamilyExpenseTracker.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? HouseholdId { get; set; }
    }
}
