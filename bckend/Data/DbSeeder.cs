using bckend.Enums;
using bckend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace bckend.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        var roles = new[]
        {
            UserRole.HeadChef,
            UserRole.DeliveryPerson,
            UserRole.NormalUser,
            UserRole.HealthAndSafetyOfficer,
            UserRole.FoodServer
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var users = new[]
        {
            new { UserName = "headchef", FullName = "Amara Njeri", Email = "headchef@inventorymanagement.local", Role = UserRole.HeadChef },
            new { UserName = "delivery1", FullName = "Daniel Otieno", Email = "delivery@inventorymanagement.local", Role = UserRole.DeliveryPerson },
            new { UserName = "worker1", FullName = "Kevin Mwangi", Email = "worker@inventorymanagement.local", Role = UserRole.NormalUser },
            new { UserName = "hso1", FullName = "Grace Achieng", Email = "hso@inventorymanagement.local", Role = UserRole.HealthAndSafetyOfficer },
            new { UserName = "server1", FullName = "Noah Kimani", Email = "server@inventorymanagement.local", Role = UserRole.FoodServer }
        };

        foreach (var seedUser in users)
        {
            var existing = await userManager.Users.FirstOrDefaultAsync(u => u.UserName == seedUser.UserName);
            if (existing is null)
            {
                var user = new AppUser
                {
                    UserName = seedUser.UserName,
                    Email = seedUser.Email,
                    FullName = seedUser.FullName,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var created = await userManager.CreateAsync(user, "Pass@123");
                if (created.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, seedUser.Role);
                }
            }
        }

        var contentRoot = AppContext.BaseDirectory;
        await SeedInventoryFromJsonAsync(db, contentRoot);
    }

    private static async Task SeedInventoryFromJsonAsync(AppDbContext db, string contentRoot)
    {
        var seedFilePath = ResolveSeedFilePath(contentRoot);
        if (!File.Exists(seedFilePath))
        {
            return;
        }

        var json = await File.ReadAllTextAsync(seedFilePath);
        var seedItems = JsonSerializer.Deserialize<List<InventorySeedItem>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (seedItems is null || seedItems.Count == 0)
        {
            return;
        }

        var existingNames = await db.InventoryItems
            .Select(i => i.Name.ToLower())
            .ToHashSetAsync();

        var newItems = new List<InventoryItem>();
        foreach (var seedItem in seedItems)
        {
            if (string.IsNullOrWhiteSpace(seedItem.Name) || existingNames.Contains(seedItem.Name.ToLower()))
            {
                continue;
            }

            newItems.Add(new InventoryItem
            {
                Name = seedItem.Name.Trim(),
                Category = seedItem.Category.Trim(),
                Quantity = seedItem.Quantity,
                Unit = seedItem.Unit.Trim(),
                ExpiryDate = seedItem.ExpiryDate,
                SupplierName = seedItem.SupplierName.Trim(),
                StorageZone = seedItem.StorageZone.Trim(),
                MinimumThreshold = seedItem.MinimumThreshold,
                LastRestockedAt = seedItem.LastRestockedAt,
                IsHazardous = seedItem.IsHazardous
            });
        }

        if (newItems.Count > 0)
        {
            db.InventoryItems.AddRange(newItems);
            await db.SaveChangesAsync();
        }
    }

    private static string ResolveSeedFilePath(string contentRoot)
    {
        var directPath = Path.Combine(contentRoot, "Data", "SeedData", "inventory-items.seed.json");
        if (File.Exists(directPath))
        {
            return directPath;
        }

        return Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "..", "Data", "SeedData", "inventory-items.seed.json"));
    }

    private sealed record InventorySeedItem(
        string Name,
        string Category,
        decimal Quantity,
        string Unit,
        DateTime ExpiryDate,
        string SupplierName,
        string StorageZone,
        decimal MinimumThreshold,
        DateTime LastRestockedAt,
        bool IsHazardous
    );
}
