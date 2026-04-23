using bckend.Enums;

namespace bckend.Models;

public class InventoryTransaction
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public InventoryTransactionType Type { get; set; }
    public decimal QuantityChanged { get; set; }
    public decimal QuantityAfterChange { get; set; }
    public DateTime TimestampUtc { get; set; }
    public string PerformedByUserId { get; set; } = string.Empty;
    public AppUser? PerformedByUser { get; set; }
    public string Notes { get; set; } = string.Empty;
}
