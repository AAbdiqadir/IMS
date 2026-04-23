namespace bckend.Models;

public class ReorderRecord
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public decimal OrderedQuantity { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderedAtUtc { get; set; }
    public string Status { get; set; } = "Submitted";
}
