using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using CampusMarket.Services;
using Microsoft.EntityFrameworkCore;


namespace CampusMarket.Controllers;

public class ListingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly ProductAssistantService _assistantService;

    public ListingsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment,
        ProductAssistantService assistantService)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _assistantService = assistantService;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, string? condition, string? sortOrder)
    {
        var currentUserId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole(SeedData.RoleAdmin);

        var query = _context.Listings
            .Include(l => l.Category)
            .Include(l => l.Seller)
            .AsQueryable();

        if (!isAdmin)
        {
            if (!string.IsNullOrEmpty(currentUserId))
            {
                query = query.Where(l => l.Status == ListingStatus.Approved || l.SellerId == currentUserId);
            }
            else
            {
                query = query.Where(l => l.Status == ListingStatus.Approved);
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(l => l.Title.Contains(search));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(l => l.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrEmpty(condition) && ProductCondition.All.Contains(condition))
        {
            query = query.Where(l => l.Condition == condition);
        }

        query = sortOrder switch
        {
            "price_asc" => query.OrderBy(l => l.Price).ThenByDescending(l => l.CreatedAt),
            "price_desc" => query.OrderByDescending(l => l.Price).ThenByDescending(l => l.CreatedAt),
            "rating_asc" => query.OrderBy(l => l.AverageRating).ThenByDescending(l => l.CreatedAt),
            "rating_desc" => query.OrderByDescending(l => l.AverageRating).ThenByDescending(l => l.CreatedAt),
            _ => query.OrderByDescending(l => l.CreatedAt)
        };

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(),
            "Id",
            "Name",
            categoryId);

        ViewBag.Conditions = new SelectList(ProductCondition.All, condition);

        ViewBag.SortOptions = new SelectList(new List<SelectListItem>
    {
        new SelectListItem("Cele mai noi", ""),
        new SelectListItem("Preț crescător", "price_asc"),
        new SelectListItem("Preț descrescător", "price_desc"),
        new SelectListItem("Rating crescător", "rating_asc"),
        new SelectListItem("Rating descrescător", "rating_desc")
    }, "Value", "Text", sortOrder);

        ViewBag.Search = search;
        ViewBag.SelectedCategoryId = categoryId;

        var listings = await query.ToListAsync();
        return View(listings);
    }

    public async Task<IActionResult> Details(int id)
    {
        var listing = await _context.Listings
            .Include(l => l.Category)
            .Include(l => l.Seller)
            .Include(l => l.Reviews)
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (listing == null)
        {
            return NotFound();
        }

        var currentUserId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole(SeedData.RoleAdmin);
        var isOwner = !string.IsNullOrEmpty(currentUserId) && listing.SellerId == currentUserId;

        if (listing.Status != ListingStatus.Approved && !isOwner && !isAdmin)
        {
            return NotFound();
        }

        ViewBag.CurrentUserId = currentUserId;
        ViewBag.CanManageFaqs = isOwner || isAdmin;
        ViewBag.Faqs = await _context.ListingFaqs
            .AsNoTracking()
            .Where(f => f.ListingId == id)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();
        return View(listing);
    }

    [Authorize(Roles = $"{SeedData.RoleSeller},{SeedData.RoleAdmin}")]
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new Listing { Condition = ProductCondition.Used, Stock = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{SeedData.RoleSeller},{SeedData.RoleAdmin}")]
    public async Task<IActionResult> Create(Listing listing, IFormFile? imageFile)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (currentUserId == null)
        {
            return Challenge();
        }

        listing.SellerId = currentUserId;
        listing.Status = ListingStatus.Pending;
        listing.AdminFeedback = null;

        ModelState.Remove(nameof(Listing.SellerId));
        ModelState.Remove(nameof(Listing.Status));

        if (!ProductCondition.All.Contains(listing.Condition))
        {
            ModelState.AddModelError(nameof(Listing.Condition), "Selectează o stare validă a produsului.");
        }

        if (imageFile == null || imageFile.Length == 0)
        {
            ModelState.AddModelError(nameof(Listing.ImagePath), "Imaginea produsului este obligatorie.");
        }
        else
        {
            listing.ImagePath = await SaveImageAsync(imageFile);
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(listing.CategoryId);
            return View(listing);
        }

        listing.CreatedAt = DateTime.UtcNow;
        listing.AverageRating = 0;

        _context.Listings.Add(listing);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost propus și este în starea „În așteptare” până la aprobarea administratorului.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
        {
            return NotFound();
        }

        if (!await CanManageListingAsync(listing))
        {
            return Forbid();
        }

        await PopulateDropdownsAsync(listing.CategoryId);
        return View(listing);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Edit(int id, Listing model, IFormFile? imageFile)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
        {
            return NotFound();
        }

        if (!await CanManageListingAsync(listing))
        {
            return Forbid();
        }

        ModelState.Remove(nameof(Listing.SellerId));
        ModelState.Remove(nameof(Listing.Status));

        if (!ProductCondition.All.Contains(model.Condition))
        {
            ModelState.AddModelError(nameof(Listing.Condition), "Selectează o stare validă a produsului.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model.CategoryId);
            return View(model);
        }

        listing.Title = model.Title.Trim();
        listing.Description = model.Description.Trim();
        listing.Price = model.Price;
        listing.Stock = model.Stock;
        listing.Condition = model.Condition;
        listing.CategoryId = model.CategoryId;

        listing.Status = ListingStatus.Pending;

        if (imageFile != null && imageFile.Length > 0)
        {
            listing.ImagePath = await SaveImageAsync(imageFile);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost actualizat și a trecut în starea „În așteptare” pentru re-aprobare.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Approve(int id, string? adminFeedback)
    {
        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
        {
            return NotFound();
        }

        listing.Status = ListingStatus.Approved;
        listing.AdminFeedback = string.IsNullOrWhiteSpace(adminFeedback) ? null : adminFeedback.Trim();
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost aprobat și este acum vizibil în platformă.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Reject(int id, string? adminFeedback)
    {
        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
        {
            return NotFound();
        }

        listing.Status = ListingStatus.Rejected;
        listing.AdminFeedback = string.IsNullOrWhiteSpace(adminFeedback) ? null : adminFeedback.Trim();
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost respins.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
        {
            return NotFound();
        }

        if (!await CanManageListingAsync(listing))
        {
            return Forbid();
        }

        _context.Listings.Remove(listing);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Anunțul a fost șters.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AddReview(int listingId, int? rating, string? comment)
    {
        var listing = await _context.Listings
            .Include(l => l.Reviews)
            .FirstOrDefaultAsync(l => l.Id == listingId);

        if (listing == null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        if (userId == null)
        {
            return Challenge();
        }

        if (rating.HasValue && (rating.Value < 1 || rating.Value > 5))
        {
            TempData["ErrorMessage"] = "Rating-ul trebuie să fie între 1 și 5.";
            return RedirectToAction(nameof(Details), new { id = listingId });
        }

        var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (!rating.HasValue && trimmedComment == null)
        {
            TempData["ErrorMessage"] = "Introdu un rating (1-5) sau un comentariu.";
            return RedirectToAction(nameof(Details), new { id = listingId });
        }

        var review = new Review
        {
            ListingId = listingId,
            UserId = userId,
            Rating = rating,
            Comment = trimmedComment,
            CreatedAt = DateTime.UtcNow
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        await RecalculateAverageRatingAsync(listingId);

        TempData["SuccessMessage"] = "Review-ul a fost adăugat.";
        return RedirectToAction(nameof(Details), new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> EditReview(int id, int? rating, string? comment)
    {
        var review = await _context.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }

        var currentUserId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(currentUserId) || review.UserId != currentUserId)
        {
            return Forbid();
        }

        if (rating.HasValue && (rating.Value < 1 || rating.Value > 5))
        {
            TempData["ErrorMessage"] = "Rating-ul trebuie să fie între 1 și 5.";
            return RedirectToAction(nameof(Details), new { id = review.ListingId });
        }

        var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (!rating.HasValue && trimmedComment == null)
        {
            TempData["ErrorMessage"] = "Introdu un rating (1-5) sau un comentariu.";
            return RedirectToAction(nameof(Details), new { id = review.ListingId });
        }

        review.Rating = rating;
        review.Comment = trimmedComment;

        await _context.SaveChangesAsync();
        await RecalculateAverageRatingAsync(review.ListingId);

        TempData["SuccessMessage"] = "Review-ul a fost actualizat.";
        return RedirectToAction(nameof(Details), new { id = review.ListingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await _context.Reviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }

        var currentUserId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole(SeedData.RoleAdmin);

        if (review.UserId != currentUserId && !isAdmin)
        {
            return Forbid();
        }

        var listingId = review.ListingId;
        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();

        await RecalculateAverageRatingAsync(listingId);

        TempData["SuccessMessage"] = "Review-ul a fost șters, iar scorul anunțului a fost recalculat.";
        return RedirectToAction(nameof(Details), new { id = listingId });
    }

    private async Task<bool> CanManageListingAsync(Listing listing)
    {
        var userId = _userManager.GetUserId(User);
        return listing.SellerId == userId || User.IsInRole(SeedData.RoleAdmin);
    }

    private async Task RecalculateAverageRatingAsync(int listingId)
    {
        var listing = await _context.Listings.FindAsync(listingId);
        if (listing == null) return;

        var ratings = await _context.Reviews
            .Where(r => r.ListingId == listingId && r.Rating.HasValue)
            .Select(r => r.Rating!.Value)
            .ToListAsync();

        listing.AverageRating = ratings.Count > 0 ? Math.Round(ratings.Average(), 2) : 0;
        await _context.SaveChangesAsync();
    }

    private async Task PopulateDropdownsAsync(int? selectedCategoryId = null)
    {
        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(),
            "Id",
            "Name",
            selectedCategoryId);

        ViewBag.Conditions = new SelectList(ProductCondition.All);
    }

    private async Task<string> SaveImageAsync(IFormFile imageFile)
    {
        var folderPath = Path.Combine(_environment.WebRootPath, "images", "listings");
        Directory.CreateDirectory(folderPath);

        var extension = Path.GetExtension(imageFile.FileName);
        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(folderPath, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await imageFile.CopyToAsync(stream);

        return $"/images/listings/{fileName}";
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AddFaq(int listingId, string question, string answer)
    {
        var listing = await _context.Listings.FindAsync(listingId);
        if (listing == null)
        {
            return NotFound();
        }

        if (!await CanManageListingAsync(listing))
        {
            return Forbid();
        }

        var trimmedQuestion = question?.Trim() ?? string.Empty;
        var trimmedAnswer = answer?.Trim() ?? string.Empty;

        if (trimmedQuestion.Length < 3 || trimmedAnswer.Length < 2)
        {
            TempData["ErrorMessage"] = "Completează atât întrebarea, cât și răspunsul pentru FAQ.";
            return RedirectToAction(nameof(Details), new { id = listingId });
        }

        _context.ListingFaqs.Add(new ListingFaq
        {
            ListingId = listingId,
            Question = trimmedQuestion,
            Answer = trimmedAnswer,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Întrebarea frecventă a fost adăugată.";
        return RedirectToAction(nameof(Details), new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteFaq(int id)
    {
        var faq = await _context.ListingFaqs.FindAsync(id);
        if (faq == null)
        {
            return NotFound();
        }

        var listing = await _context.Listings.FindAsync(faq.ListingId);
        if (listing == null)
        {
            return NotFound();
        }

        if (!await CanManageListingAsync(listing))
        {
            return Forbid();
        }

        var listingId = faq.ListingId;
        _context.ListingFaqs.Remove(faq);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Întrebarea frecventă a fost ștearsă.";
        return RedirectToAction(nameof(Details), new { id = listingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AskAssistant(int listingId, string question)
    {
        var listing = await _context.Listings.FindAsync(listingId);
        if (listing == null)
        {
            return NotFound();
        }

        var currentUserId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole(SeedData.RoleAdmin);
        var isOwner = !string.IsNullOrEmpty(currentUserId) && listing.SellerId == currentUserId;

        if (listing.Status != ListingStatus.Approved && !isOwner && !isAdmin)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(question))
        {
            return Json(new { answer = "Te rugăm să introduci o întrebare." });
        }

        var answer = await _assistantService.AskAsync(listingId, question.Trim());
        return Json(new { answer });
    }
}