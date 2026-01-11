using FamilyExpenseTracker.Models;
using FamilyExpenseTracker.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CoupleExpenseTracker.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {

        public DbSet<Expense> Expenses { get; set; }
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Expense>()
                .Property(e => e.Amount)
                .HasPrecision(18, 2); 

            builder.Entity<Expense>().HasIndex(e => e.HouseholdId);

            builder.Entity<ApplicationUser>().HasIndex(u => u.HouseholdId);
        }
    }
}