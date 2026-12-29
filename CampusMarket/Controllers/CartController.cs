using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CartController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var items = await _context.CartItems
            .Include(c => c.Listing)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.AddedAt)
            .ToListAsync();

        return View(items);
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

        if (listing.SellerId == userId)
        {
            TempData["ErrorMessage"] = "Nu poți adăuga în coș propriul anunț.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        if (listing.Stock <= 0)
        {
            TempData["ErrorMessage"] = "Produsul nu mai este disponibil.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        var item = await _context.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ListingId == listingId);

        if (item == null)
        {
            _context.CartItems.Add(new CartItem { UserId = userId, ListingId = listingId, Quantity = 1 });
        }
        else if (item.Quantity < listing.Stock)
        {
            item.Quantity++;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Produsul a fost adăugat în coș.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int id, int quantity)
    {
        var userId = _userManager.GetUserId(User);
        var item = await _context.CartItems
            .Include(c => c.Listing)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (item == null)
        {
            return NotFound();
        }

        var stock = item.Listing!.Stock;

        if (stock <= 0)
        {
            TempData["ErrorMessage"] = "Produsul nu mai este disponibil.";
        }
        else if (quantity < 1 || quantity > stock)
        {
            TempData["ErrorMessage"] = $"Cantitatea trebuie să fie între 1 și {stock}.";
        }
        else
        {
            item.Quantity = quantity;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = _userManager.GetUserId(User);
        var item = await _context.CartItems
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (item == null)
        {
            return NotFound();
        }

        _context.CartItems.Remove(item);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Produsul a fost eliminat din coș.";
        return RedirectToAction(nameof(Index));
    }
}