namespace Inventory.Domain.Events;

public sealed record StockBelowThresholdEvent(
    Guid ProductId,
    string ProductName,
    Guid WarehouseId,
    string WarehouseName,
    int CurrentQuantity,
    int Threshold);
