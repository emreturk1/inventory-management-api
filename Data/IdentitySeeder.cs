using InventoryApi.Models;
using Microsoft.AspNetCore.Identity;

namespace InventoryApi.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        string[] roles = { "Admin", "Staff" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                EnsureSuccess(result);
            }
        }

        var email = configuration["Admin:Email"]
            ?? throw new InvalidOperationException(
                "Admin email is not configured.");

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            var password = configuration["Admin:Password"]
                ?? throw new InvalidOperationException(
                    "Admin password is not configured.");

            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                LockoutEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            EnsureSuccess(
                await userManager.CreateAsync(admin, password));

            EnsureSuccess(
                await userManager.AddToRoleAsync(admin, "Admin"));
        }
        else if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            throw new InvalidOperationException(
                "Configured admin account has an invalid role.");
        }

        await transaction.CommitAsync();
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(", ",
                result.Errors.Select(e => e.Description));

            throw new InvalidOperationException(errors);
        }
    }
}
