namespace Inventory.Application.DTOs;

public record SellLineDto(Guid StockBatchId, Guid SupplierId, int Quantity, decimal UnitCost);
public record SellProductResult(IReadOnlyList<SellLineDto> Lines, int TotalSold);

public record SellProductRequest(Guid ProductId, Guid WarehouseId, int Quantity);

public record ReceiveStockRequest(
    Guid ProductId,
    Guid WarehouseId,
    Guid SupplierId,
    int Quantity,
    decimal PurchasePrice,
    DateTime? ReceivedDate = null);

public record InitiateTransferRequest(
    Guid ProductId,
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    int Quantity);

public record InventoryReportItemDto(
    Guid ProductId,
    string ProductName,
    string Sku,
    string Category,
    Guid WarehouseId,
    string WarehouseName,
    Guid SupplierId,
    string SupplierName,
    Guid BatchId,
    int RemainingQuantity,
    decimal PurchasePrice,
    DateTime ReceivedDate);

public record SalesBySupplierItemDto(
    Guid ProductId,
    string ProductName,
    Guid SupplierId,
    string SupplierName,
    int QuantitySold,
    decimal TotalCost);

public record ProductDto(Guid Id, string Name, string Sku, string Category, int LowStockThreshold);
public record WarehouseDto(Guid Id, string Name, string Location);
public record SupplierDto(Guid Id, string Name, string Contact);
