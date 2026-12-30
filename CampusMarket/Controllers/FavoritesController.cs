using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class FavoritesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public FavoritesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var favorites = await _context.Favorites
            .Include(f => f.Listing)
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.AddedAt)
            .ToListAsync();

        return View(favorites);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int listingId)
    {
        var userId = _userManager.GetUserId(User)!;
        var listing = await _context.Listings.FindAsync(listingId);

        if (listing == null || listing.Status != ListingStatus.Approved)
        {
            return NotFound();
        }

        var exists = await _context.Favorites
            .AnyAsync(f => f.UserId == userId && f.ListingId == listingId);

        if (exists)
        {
            TempData["ErrorMessage"] = "Anunțul este deja la favorite.";
        }
        else
        {
            _context.Favorites.Add(new Favorite { UserId = userId, ListingId = listingId });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Anunțul a fost adăugat la favorite.";
        }

        return RedirectToAction("Details", "Listings", new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = _userManager.GetUserId(User);
        var favorite = await _context.Favorites
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (favorite == null)
        {
            return NotFound();
        }

        _context.Favorites.Remove(favorite);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost eliminat din favorite.";
        return RedirectToAction(nameof(Index));
    }
}