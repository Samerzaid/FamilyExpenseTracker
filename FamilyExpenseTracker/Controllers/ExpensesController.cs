using CoupleExpenseTracker.Data;
using FamilyExpenseTracker.Data;
using FamilyExpenseTracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FamilyExpenseTracker.Controllers
{
    [Authorize]
    public class ExpensesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExpensesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(Person? person, Category? category, DateTime? from, DateTime? to)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user!.HouseholdId))
                return RedirectToAction("Manage", "Household");

            // ترقية بيانات قديمة بدون HouseholdId (تشغيل أول مرة فقط)
            var myOrphans = await _db.Expenses
                .Where(e => e.UserId == user.Id && e.HouseholdId == null)
                .ToListAsync();
            if (myOrphans.Count > 0)
            {
                myOrphans.ForEach(e => e.HouseholdId = user.HouseholdId);
                await _db.SaveChangesAsync();
            }

            // الاستعلام الأساسي (حسب فلترة الصفحة)
            var q = _db.Expenses.AsQueryable().Where(e => e.HouseholdId == user.HouseholdId);

            if (person.HasValue) q = q.Where(e => e.Person == person);
            if (category.HasValue) q = q.Where(e => e.Category == category);
            if (from.HasValue) q = q.Where(e => e.Date >= from.Value.Date);
            if (to.HasValue) q = q.Where(e => e.Date <= to.Value.Date);

            q = q.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id);
            var list = await q.ToListAsync();

            // ----- ملخص شهري مستقل عن فلاتر الصفحة -----
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var nextMonth = monthStart.AddMonths(1);

            var monthData = await _db.Expenses
    .Where(e => e.HouseholdId == user.HouseholdId && e.Date >= monthStart && e.Date < nextMonth)
    .ToListAsync();

            // الآن نحسب القيم في الذاكرة
            var meMonth = monthData.Where(e => e.Person == Person.Me).Sum(e => e.Amount);
            var spouseMonth = monthData.Where(e => e.Person == Person.Spouse).Sum(e => e.Amount);
            var totalMonth = monthData.Sum(e => e.Amount);

            var topCats = monthData
                .GroupBy(e => e.Category)
                .Select(g => new { Category = g.Key, Total = g.Sum(x => x.Amount) })
                .OrderByDescending(x => x.Total)
                .Take(3)
                .ToList();

            // بيانات الرسم الشهري (من النتائج المعروضة بعد الفلترة)
            var monthly = list
                .GroupBy(e => new { e.Date.Year, e.Date.Month, e.Person })
                .Select(g => new { Label = $"{g.Key.Year}-{g.Key.Month:00}", g.Key.Person, Total = g.Sum(x => x.Amount) })
                .OrderBy(x => x.Label)
                .ToList();

            // تمرير القيم للواجهة
            ViewBag.Monthly = monthly;
            ViewBag.Person = person;
            ViewBag.Category = category;
            ViewBag.From = from?.ToString("yyyy-MM-dd");
            ViewBag.To = to?.ToString("yyyy-MM-dd");

            ViewBag.MonthLabel = monthStart.ToString("yyyy-MM");
            ViewBag.MeMonth = meMonth;
            ViewBag.SpouseMonth = spouseMonth;
            ViewBag.TotalMonth = totalMonth;
            ViewBag.TopCats = topCats;

            return View(list);
        }

        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user!.HouseholdId))
                return RedirectToAction("Manage", "Household");

            return View(new Expense { Date = DateTime.Today, Person = Person.Me });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Expense model)
        {
            if (!ModelState.IsValid) return View(model);
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user!.HouseholdId))
                return RedirectToAction("Manage", "Household");

            model.UserId = user.Id;
            model.HouseholdId = user.HouseholdId;

            _db.Add(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var e = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id && x.HouseholdId == user!.HouseholdId);
            if (e == null) return NotFound();
            return View(e);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Expense model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.GetUserAsync(User);
            var exists = await _db.Expenses.AnyAsync(x => x.Id == id && x.HouseholdId == user!.HouseholdId);
            if (!exists) return NotFound();

            model.UserId = user!.Id;
            model.HouseholdId = user.HouseholdId;

            _db.Update(model);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var e = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id && x.HouseholdId == user!.HouseholdId);
            if (e == null) return NotFound();
            return View(e);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var e = await _db.Expenses.FirstOrDefaultAsync(x => x.Id == id && x.HouseholdId == user!.HouseholdId);
            if (e != null)
            {
                _db.Remove(e);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}