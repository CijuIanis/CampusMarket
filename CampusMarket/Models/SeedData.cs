using Microsoft.AspNetCore.Identity;

namespace CampusMarket.Models;

public class SeedData
{
    public const string RoleAdmin = "Admin";
    public const string RoleSeller = "Seller";
    public const string RoleUser = "User";

    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = { RoleAdmin, RoleSeller, RoleUser };

        foreach (var role in roles)
        {
            if(!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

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
}
