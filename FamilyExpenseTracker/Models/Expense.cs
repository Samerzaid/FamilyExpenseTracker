using System.ComponentModel.DataAnnotations;

namespace FamilyExpenseTracker.Models
{
    public enum Person { Me = 0, Spouse = 1 }
    public enum Category { Groceries, Dining, Transport, Bills, Health, Entertainment, Gifts, Other }

    public class Expense
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Range(0.01, 999999)]
        public decimal Amount { get; set; }

        [DataType(DataType.Date)]
        public DateTime Date { get; set; } = DateTime.Today;

        public Person Person { get; set; }
        public Category Category { get; set; }

        [StringLength(240)]
        public string? Notes { get; set; }

        // ربط بالمستخدم (الهوية)
        public string? UserId { get; set; }
        public string? HouseholdId { get; set; }
    }
}