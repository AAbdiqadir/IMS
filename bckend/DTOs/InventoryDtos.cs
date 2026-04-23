namespace bckend.DTOs;

public record InventoryItemCreateRequest(
    string Name,
    string Category,
    decimal Quantity,
    string Unit,
    DateTime ExpiryDate,
    string SupplierName,
    string StorageZone,
    decimal MinimumThreshold,
    bool IsHazardous
);

public record InventoryAdjustmentRequest(int ItemId, decimal Quantity, string Notes);

public record DeliveryRecordRequest(int ItemId, decimal Quantity, DateTime ExpiryDate, string Notes);
