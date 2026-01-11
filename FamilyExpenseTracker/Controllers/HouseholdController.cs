using CoupleExpenseTracker.Data;
using FamilyExpenseTracker.Data;
using FamilyExpenseTracker.Data;
using FamilyExpenseTracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CoupleExpenseTracker.Controllers
{
    [Authorize]
    public class HouseholdController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _db;

        public HouseholdController(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
        {
            _userManager = userManager;
            _db = db;
        }

        // عرض الكود وأعضاء المنزل - وإنشاء كود لو مافيه
        public async Task<IActionResult> Manage()
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user!.HouseholdId))
            {
                user.HouseholdId = Guid.NewGuid().ToString("N")[..8].ToUpper();
                await _userManager.UpdateAsync(user);
            }

            var members = await _userManager.Users
                .Where(u => u.HouseholdId == user.HouseholdId)
                .Select(u => u.Email!)
                .ToListAsync();

            ViewBag.HouseholdId = user.HouseholdId;
            ViewBag.Members = members;
            ViewBag.Msg = TempData["Msg"];
            return View();
        }

        [HttpGet]
        public IActionResult Join() => View(new JoinHouseholdVm());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(JoinHouseholdVm model)
        {
            if (!ModelState.IsValid) return View(model);

            var code = model.Code.Trim().ToUpper();
            var exists = await _userManager.Users.AnyAsync(u => u.HouseholdId == code);
            if (!exists)
            {
                ModelState.AddModelError(nameof(model.Code), "Household code not found.");
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            user!.HouseholdId = code;
            var res = await _userManager.UpdateAsync(user);
            if (!res.Succeeded)
            {
                ModelState.AddModelError("", "Failed to join household. Try again.");
                return View(model);
            }

            TempData["Msg"] = "Joined household successfully!";
            return RedirectToAction(nameof(Manage));
        }
    }

    public class JoinHouseholdVm
    {
        [Required, StringLength(16, MinimumLength = 4)]
        public string Code { get; set; } = "";
    }
}