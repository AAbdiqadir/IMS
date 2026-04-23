using bckend.Data;
using bckend.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bckend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{UserRole.HeadChef},{UserRole.HealthAndSafetyOfficer}")]
public class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult> GetSummary()
    {
        var now = DateTime.UtcNow;
        var in3Days = now.AddDays(3);

        var currentStock = await db.InventoryItems
            .Select(i => new { i.Id, i.Name, i.Quantity, i.Unit, i.MinimumThreshold })
            .ToListAsync();

        var expiredItems = await db.InventoryItems
            .Where(i => i.ExpiryDate < now)
            .Select(i => new { i.Name, i.ExpiryDate })
            .ToListAsync();

        var expirySchedule = await db.InventoryItems
            .Where(i => i.ExpiryDate >= now && i.ExpiryDate <= in3Days)
            .Select(i => new { i.Name, i.ExpiryDate })
            .ToListAsync();

        var lowStockItems = await db.InventoryItems
            .Where(i => i.Quantity <= i.MinimumThreshold)
            .Select(i => new { i.Name, i.Quantity, i.MinimumThreshold })
            .ToListAsync();

        var deliveryRecords = await db.InventoryTransactions
            .Where(t => t.Type == InventoryTransactionType.Delivery)
            .OrderByDescending(t => t.TimestampUtc)
            .Take(50)
            .Select(t => new { t.InventoryItemId, t.QuantityChanged, t.TimestampUtc, t.Notes })
            .ToListAsync();

        var reorderHistory = await db.ReorderRecords
            .OrderByDescending(r => r.OrderedAtUtc)
            .Take(50)
            .Select(r => new { r.InventoryItemId, r.OrderedQuantity, r.SupplierName, r.OrderedAtUtc, r.Status })
            .ToListAsync();

        var activityLogs = await db.InventoryTransactions
            .OrderByDescending(t => t.TimestampUtc)
            .Take(100)
            .Select(t => new { t.InventoryItemId, t.Type, t.QuantityChanged, t.TimestampUtc, t.PerformedByUserId, t.Notes })
            .ToListAsync();

        return Ok(new
        {
            GeneratedAtUtc = now,
            CurrentStock = currentStock,
            ExpiredItems = expiredItems,
            ExpirySchedules = expirySchedule,
            LowStockItems = lowStockItems,
            DeliveryRecords = deliveryRecords,
            ReorderHistory = reorderHistory,
            UserActivityLogs = activityLogs
        });
    }
}
