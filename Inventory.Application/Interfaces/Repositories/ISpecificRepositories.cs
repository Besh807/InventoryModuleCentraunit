using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IWarehouseRepository : IRepository<Warehouse>
{
    Task<IReadOnlyList<Warehouse>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface ISupplierRepository : IRepository<Supplier>
{
    Task<IReadOnlyList<Supplier>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IStockBatchRepository : IRepository<StockBatch>
{
    Task<List<StockBatch>> GetAvailableFifoAsync(
        Guid productId,
        Guid warehouseId,
        CancellationToken cancellationToken = default);

    Task<int> GetRemainingQuantityAsync(
        Guid productId,
        Guid warehouseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryBatchReportRow>> GetReportAsync(
        Guid? warehouseId,
        Guid? supplierId,
        string? category,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
}

public interface IStockTransactionRepository : IRepository<StockTransaction>
{
    Task<IReadOnlyList<SalesBySupplierRow>> GetSalesBySupplierAsync(
        Guid? productId,
        Guid? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
}

public interface IStockTransferRepository : IRepository<StockTransfer>
{
}

public sealed record InventoryBatchReportRow(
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

public sealed record SalesBySupplierRow(
    Guid ProductId,
    string ProductName,
    Guid SupplierId,
    string SupplierName,
    int QuantitySold,
    decimal TotalCost);
