using bckend.Data;
using bckend.Enums;
using bckend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bckend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRole.HeadChef)]
public class ReorderController(AppDbContext db) : ControllerBase
{
    [HttpPost("run-weekly")]
    public async Task<ActionResult> RunWeeklyStockCheck()
    {
        var lowOrPredictedItems = await db.InventoryItems
            .Where(i => i.Quantity <= i.MinimumThreshold)
            .ToListAsync();

        var createdOrders = new List<ReorderRecord>();

        foreach (var item in lowOrPredictedItems)
        {
            var quantityToOrder = Math.Max(item.MinimumThreshold * 2 - item.Quantity, item.MinimumThreshold);
            var reorder = new ReorderRecord
            {
                InventoryItemId = item.Id,
                OrderedQuantity = quantityToOrder,
                SupplierName = item.SupplierName,
                OrderedAtUtc = DateTime.UtcNow,
                Status = "Submitted"
            };

            createdOrders.Add(reorder);

            db.InventoryTransactions.Add(new InventoryTransaction
            {
                InventoryItemId = item.Id,
                Type = InventoryTransactionType.AutoReorder,
                QuantityChanged = quantityToOrder,
                QuantityAfterChange = item.Quantity,
                TimestampUtc = DateTime.UtcNow,
                PerformedByUserId = User.FindFirst("sub")?.Value ?? string.Empty,
                Notes = "Automatic reorder triggered"
            });
        }

        db.ReorderRecords.AddRange(createdOrders);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Weekly stock check completed.",
            OrdersCreated = createdOrders.Count,
            Orders = createdOrders.Select(o => new { o.InventoryItemId, o.OrderedQuantity, o.SupplierName, o.OrderedAtUtc })
        });
    }
}
