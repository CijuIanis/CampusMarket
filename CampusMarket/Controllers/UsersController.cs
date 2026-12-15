using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public class UserManagementItem
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public bool IsSeller { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsActive { get; set; }
    }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var model = new List<UserManagementItem>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var isLockedOut = user.LockoutEnabled &&
                              user.LockoutEnd.HasValue &&
                              user.LockoutEnd.Value > DateTimeOffset.UtcNow;

            model.Add(new UserManagementItem
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                FullName = user.FullName,
                Roles = roles,
                IsSeller = roles.Contains(SeedData.RoleSeller),
                IsAdmin = roles.Contains(SeedData.RoleAdmin),
                IsActive = !isLockedOut
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSellerRole(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, SeedData.RoleSeller))
        {
            var removeResult = await _userManager.RemoveFromRoleAsync(user, SeedData.RoleSeller);
            if (removeResult.Succeeded)
            {
                TempData["SuccessMessage"] = $"Rolul de vânzător a fost revocat pentru {user.Email}.";
            }
            else
            {
                TempData["ErrorMessage"] = "Nu s-a putut revoca rolul de vânzător.";
            }
        }
        else
        {
            var addResult = await _userManager.AddToRoleAsync(user, SeedData.RoleSeller);
            if (addResult.Succeeded)
            {
                TempData["SuccessMessage"] = $"Utilizatorul {user.Email} a primit rolul de vânzător.";
            }
            else
            {
                TempData["ErrorMessage"] = "Nu s-a putut atribui rolul de vânzător.";
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var currentAdminId = _userManager.GetUserId(User);
        if (user.Id == currentAdminId)
        {
            TempData["ErrorMessage"] = "Nu îți poți dezactiva propriul cont de administrator.";
            return RedirectToAction(nameof(Index));
        }

        var isLockedOut = user.LockoutEnabled &&
                          user.LockoutEnd.HasValue &&
                          user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        if (isLockedOut)
        {
            user.LockoutEnd = null;
            TempData["SuccessMessage"] = $"Contul {user.Email} a fost reactivat.";
        }
        else
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
            TempData["SuccessMessage"] = $"Contul {user.Email} a fost dezactivat.";
        }

        await _userManager.UpdateAsync(user);
        return RedirectToAction(nameof(Index));
    }
}
