using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class SellerRequestsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SellerRequestsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var requests = await _context.SellerRequests
            .Where(r => r.UserId == user.Id)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var isAlreadySeller = await _userManager.IsInRoleAsync(user, SeedData.RoleSeller);
        var isAdmin = await _userManager.IsInRoleAsync(user, SeedData.RoleAdmin);
        var hasPendingRequest = requests.Any(r => r.Status == SellerRequestStatuses.Pending);

        ViewBag.CanSubmitRequest = !isAlreadySeller && !isAdmin && !hasPendingRequest;
        ViewBag.IsAlreadySeller = isAlreadySeller;
        ViewBag.HasPendingRequest = hasPendingRequest;

        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? message)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        if (await _userManager.IsInRoleAsync(user, SeedData.RoleSeller) ||
            await _userManager.IsInRoleAsync(user, SeedData.RoleAdmin))
        {
            TempData["ErrorMessage"] = "Ai deja drepturi de vânzător în platformă.";
            return RedirectToAction(nameof(Index));
        }

        var hasPending = await _context.SellerRequests
            .AnyAsync(r => r.UserId == user.Id && r.Status == SellerRequestStatuses.Pending);

        if (hasPending)
        {
            TempData["ErrorMessage"] = "Ai deja o cerere în așteptare. Așteaptă decizia administratorului.";
            return RedirectToAction(nameof(Index));
        }

        var request = new SellerRequest
        {
            UserId = user.Id,
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim(),
            Status = SellerRequestStatuses.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.SellerRequests.Add(request);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cererea pentru rolul de vânzător a fost trimisă și este în așteptare.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Manage()
    {
        var requests = await _context.SellerRequests
            .Include(r => r.User)
            .OrderBy(r => r.Status == SellerRequestStatuses.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Approve(int id, string? adminNote)
    {
        var request = await _context.SellerRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
        {
            return NotFound();
        }

        if (request.Status != SellerRequestStatuses.Pending)
        {
            TempData["ErrorMessage"] = "Această cerere a fost deja procesată.";
            return RedirectToAction(nameof(Manage));
        }

        var user = request.User ?? await _userManager.FindByIdAsync(request.UserId);
        if (user == null)
        {
            TempData["ErrorMessage"] = "Utilizatorul asociat cererii nu a fost găsit.";
            return RedirectToAction(nameof(Manage));
        }

        if (!await _userManager.IsInRoleAsync(user, SeedData.RoleSeller))
        {
            var roleResult = await _userManager.AddToRoleAsync(user, SeedData.RoleSeller);
            if (!roleResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Nu s-a putut atribui rolul de vânzător.";
                return RedirectToAction(nameof(Manage));
            }
        }

        request.Status = SellerRequestStatuses.Approved;
        request.ReviewedAt = DateTime.UtcNow;
        request.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Cererea lui {user.Email} a fost aprobată, iar utilizatorul a primit rolul de vânzător.";
        return RedirectToAction(nameof(Manage));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Reject(int id, string? adminNote)
    {
        var request = await _context.SellerRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
        {
            return NotFound();
        }

        if (request.Status != SellerRequestStatuses.Pending)
        {
            TempData["ErrorMessage"] = "Această cerere a fost deja procesată.";
            return RedirectToAction(nameof(Manage));
        }

        request.Status = SellerRequestStatuses.Rejected;
        request.ReviewedAt = DateTime.UtcNow;
        request.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cererea a fost respinsă.";
        return RedirectToAction(nameof(Manage));
    }
}