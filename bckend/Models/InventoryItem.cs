namespace bckend.Models;

public class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string StorageZone { get; set; } = string.Empty;
    public decimal MinimumThreshold { get; set; }
    public DateTime LastRestockedAt { get; set; }
    public bool IsHazardous { get; set; }
}
