using CampusMarket.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Models;

public static class SeedData
{
    public const string RoleAdmin = "Admin";
    public const string RoleSeller = "Seller";
    public const string RoleUser = "User";

    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        using var context = new ApplicationDbContext(
            serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Creăm rolurile dacă nu există deja
        string[] roles = { RoleAdmin, RoleSeller, RoleUser };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Creăm utilizatorii inițiali dacă nu există deja
        await EnsureUserAsync(
            userManager,
            email: "admin@campusmarket.ro",
            password: "Admin1!",
            fullName: "Administrator Campus",
            role: RoleAdmin);

        await EnsureUserAsync(
            userManager,
            email: "seller@campusmarket.ro",
            password: "Seller1!",
            fullName: "Vânzător Test",
            role: RoleSeller);

        await EnsureUserAsync(
            userManager,
            email: "user@campusmarket.ro",
            password: "User1!",
            fullName: "Student Test",
            role: RoleUser);

        // 3. Creăm categoriile inițiale dacă nu există deja
        await EnsureCategoriesAsync(context);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    private static async Task EnsureCategoriesAsync(ApplicationDbContext context)
    {
        string[] defaultCategories =
        {
            "Manuale și cursuri",
            "Electronice",
            "Mobilier de cămin"
        };

        foreach (var categoryName in defaultCategories)
        {
            bool exists = await context.Categories
                .AnyAsync(c => c.Name.ToLower() == categoryName.ToLower());

            if (!exists)
            {
                context.Categories.Add(new Category { Name = categoryName });
            }
        }

        await context.SaveChangesAsync();
    }
}