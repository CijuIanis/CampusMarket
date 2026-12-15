using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

 
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    public IActionResult Create()
    {
        return View(new Category());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(category.Name))
        {
            bool duplicateName = await _context.Categories
                .AnyAsync(c => c.Name.ToLower() == category.Name.ToLower());

            if (duplicateName)
            {
                ModelState.AddModelError(nameof(Category.Name), "Există deja o categorie cu acest nume.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Categoria a fost adăugată cu succes.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        if (id != category.Id)
        {
            return BadRequest();
        }

        category.Name = category.Name?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(category.Name))
        {
            bool duplicateName = await _context.Categories
                .AnyAsync(c => c.Id != id && c.Name.ToLower() == category.Name.ToLower());

            if (duplicateName)
            {
                ModelState.AddModelError(nameof(Category.Name), "Există deja o altă categorie cu acest nume.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(category);
        }

        var existingCategory = await _context.Categories.FindAsync(id);
        if (existingCategory == null)
        {
            return NotFound();
        }

        existingCategory.Name = category.Name;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Categoria a fost actualizată cu succes.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }


        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Categoria a fost ștearsă.";
        return RedirectToAction(nameof(Index));
    }
}