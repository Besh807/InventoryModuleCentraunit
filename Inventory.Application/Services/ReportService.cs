using Inventory.Application.DTOs;
using Inventory.Application.Interfaces;

namespace Inventory.Application.Services;

public interface IReportService
{
    Task<IReadOnlyList<InventoryReportItemDto>> GetInventoryAsync(
        Guid? warehouseId,
        Guid? supplierId,
        string? category,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesBySupplierItemDto>> GetSalesBySupplierAsync(
        Guid? productId,
        Guid? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
}

public sealed class ReportService(IUnitOfWork uow) : IReportService
{
    public async Task<IReadOnlyList<InventoryReportItemDto>> GetInventoryAsync(
        Guid? warehouseId,
        Guid? supplierId,
        string? category,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var rows = await uow.StockBatches.GetReportAsync(
            warehouseId, supplierId, category, fromDate, toDate, cancellationToken);

        return rows.Select(r => new InventoryReportItemDto(
            r.ProductId, r.ProductName, r.Sku, r.Category,
            r.WarehouseId, r.WarehouseName,
            r.SupplierId, r.SupplierName,
            r.BatchId, r.RemainingQuantity, r.PurchasePrice, r.ReceivedDate)).ToList();
    }

    public async Task<IReadOnlyList<SalesBySupplierItemDto>> GetSalesBySupplierAsync(
        Guid? productId,
        Guid? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var rows = await uow.StockTransactions.GetSalesBySupplierAsync(
            productId, supplierId, fromDate, toDate, cancellationToken);

        return rows.Select(r => new SalesBySupplierItemDto(
            r.ProductId, r.ProductName,
            r.SupplierId, r.SupplierName,
            r.QuantitySold, r.TotalCost)).ToList();
    }
}
