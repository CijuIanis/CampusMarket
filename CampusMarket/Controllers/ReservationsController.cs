using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReservationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var reservations = await _context.Reservations
            .Include(r => r.Items)
                .ThenInclude(i => i.Listing)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(reservations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User)!;

        var cartItems = await _context.CartItems
            .Include(c => c.Listing)
            .Where(c => c.UserId == userId)
            .ToListAsync();

        if (!cartItems.Any())
        {
            TempData["ErrorMessage"] = "Coșul este gol.";
            return RedirectToAction("Index", "Cart");
        }

        foreach (var item in cartItems)
        {
            var listing = item.Listing!;
            if (listing.Status != ListingStatus.Approved || listing.SellerId == userId || listing.Stock < item.Quantity)
            {
                TempData["ErrorMessage"] = $"Produsul „{listing.Title}” nu mai este disponibil.";
                return RedirectToAction("Index", "Cart");
            }
        }

        var reservation = new Reservation { UserId = userId };

        foreach (var item in cartItems)
        {
            item.Listing!.Stock -= item.Quantity;
            reservation.Items.Add(new ReservationItem
            {
                ListingId = item.ListingId,
                Quantity = item.Quantity,
                UnitPrice = item.Listing.Price
            });
        }

        _context.Reservations.Add(reservation);
        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Rezervarea a fost plasată. Plata și predarea se fac direct cu vânzătorul.";
        return RedirectToAction(nameof(Index));
    }
}