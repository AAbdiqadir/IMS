using System.Security.Claims;
using bckend.Data;
using bckend.DTOs;
using bckend.Enums;
using bckend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bckend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = $"{UserRole.HeadChef},{UserRole.HealthAndSafetyOfficer},{UserRole.NormalUser},{UserRole.DeliveryPerson}")]
    public async Task<ActionResult<IEnumerable<InventoryItem>>> GetAll()
    {
        return Ok(await db.InventoryItems.OrderBy(i => i.Name).ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = UserRole.HeadChef)]
    public async Task<ActionResult<InventoryItem>> AddItem(InventoryItemCreateRequest request)
    {
        var item = new InventoryItem
        {
            Name = request.Name,
            Category = request.Category,
            Quantity = request.Quantity,
            Unit = request.Unit,
            ExpiryDate = request.ExpiryDate,
            SupplierName = request.SupplierName,
            StorageZone = request.StorageZone,
            MinimumThreshold = request.MinimumThreshold,
            LastRestockedAt = DateTime.UtcNow,
            IsHazardous = request.IsHazardous
        };

        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        await LogTransaction(item.Id, InventoryTransactionType.Insert, request.Quantity, item.Quantity, "Item created");

        return CreatedAtAction(nameof(GetAll), new { id = item.Id }, item);
    }

    [HttpPost("remove")]
    [Authorize(Roles = $"{UserRole.HeadChef},{UserRole.NormalUser}")]
    public async Task<ActionResult> RemoveItem(InventoryAdjustmentRequest request)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == request.ItemId);
        if (item is null)
        {
            return NotFound("Inventory item not found.");
        }

        if (request.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        if (item.Quantity < request.Quantity)
        {
            return BadRequest("Not enough quantity in stock.");
        }

        item.Quantity -= request.Quantity;
        await db.SaveChangesAsync();

        await LogTransaction(item.Id, InventoryTransactionType.Remove, -request.Quantity, item.Quantity, request.Notes);

        return Ok(item);
    }

    [HttpPost("delivery")]
    [Authorize(Roles = $"{UserRole.DeliveryPerson},{UserRole.HeadChef}")]
    public async Task<ActionResult> RecordDelivery(DeliveryRecordRequest request)
    {
        var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == request.ItemId);
        if (item is null)
        {
            return NotFound("Inventory item not found.");
        }

        if (request.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        item.Quantity += request.Quantity;
        item.ExpiryDate = request.ExpiryDate;
        item.LastRestockedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        await LogTransaction(item.Id, InventoryTransactionType.Delivery, request.Quantity, item.Quantity, request.Notes);

        return Ok(item);
    }

    [HttpGet("low-stock")]
    [Authorize(Roles = $"{UserRole.HeadChef},{UserRole.HealthAndSafetyOfficer}")]
    public async Task<ActionResult> LowStock()
    {
        var lowStock = await db.InventoryItems
            .Where(i => i.Quantity <= i.MinimumThreshold)
            .OrderBy(i => i.Quantity)
            .ToListAsync();

        return Ok(lowStock);
    }

    [HttpGet("expiry-alerts")]
    [Authorize(Roles = $"{UserRole.HeadChef},{UserRole.HealthAndSafetyOfficer}")]
    public async Task<ActionResult> ExpiryAlerts()
    {
        var threshold = DateTime.UtcNow.AddDays(3);
        var expiring = await db.InventoryItems
            .Where(i => i.ExpiryDate <= threshold)
            .OrderBy(i => i.ExpiryDate)
            .ToListAsync();

        return Ok(expiring);
    }

    private async Task LogTransaction(int itemId, InventoryTransactionType type, decimal quantityChanged, decimal quantityAfter, string notes)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        db.InventoryTransactions.Add(new InventoryTransaction
        {
            InventoryItemId = itemId,
            Type = type,
            QuantityChanged = quantityChanged,
            QuantityAfterChange = quantityAfter,
            TimestampUtc = DateTime.UtcNow,
            PerformedByUserId = userId,
            Notes = notes
        });

        await db.SaveChangesAsync();
    }
}
