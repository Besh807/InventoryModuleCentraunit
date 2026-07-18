using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class StockBatchRepository(InventoryDbContext db)
    : Repository<StockBatch>(db), IStockBatchRepository
{
    public async Task<List<StockBatch>> GetAvailableFifoAsync(
        Guid productId,
        Guid warehouseId,
        CancellationToken cancellationToken = default)
        => await Set
            .Where(b => b.ProductId == productId
                        && b.WarehouseId == warehouseId
                        && b.RemainingQuantity > 0)
            .OrderBy(b => b.ReceivedDate)
            .ThenBy(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<int> GetRemainingQuantityAsync(
        Guid productId,
        Guid warehouseId,
        CancellationToken cancellationToken = default)
    {
        var total = await Set
            .Where(b => b.ProductId == productId && b.WarehouseId == warehouseId)
            .SumAsync(b => (int?)b.RemainingQuantity, cancellationToken);
        return total ?? 0;
    }

    public async Task<IReadOnlyList<InventoryBatchReportRow>> GetReportAsync(
        Guid? warehouseId,
        Guid? supplierId,
        string? category,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = Set
            .AsNoTracking()
            .Include(b => b.Product)
            .Include(b => b.Warehouse)
            .Include(b => b.Supplier)
            .Where(b => b.RemainingQuantity > 0)
            .AsQueryable();

        if (warehouseId.HasValue)
            query = query.Where(b => b.WarehouseId == warehouseId.Value);

        if (supplierId.HasValue)
            query = query.Where(b => b.SupplierId == supplierId.Value);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(b => b.Product.Category == category);

        if (fromDate.HasValue)
            query = query.Where(b => b.ReceivedDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(b => b.ReceivedDate <= toDate.Value);

        return await query
            .OrderBy(b => b.Product.Name)
            .ThenBy(b => b.ReceivedDate)
            .Select(b => new InventoryBatchReportRow(
                b.ProductId,
                b.Product.Name,
                b.Product.Sku,
                b.Product.Category,
                b.WarehouseId,
                b.Warehouse.Name,
                b.SupplierId,
                b.Supplier.Name,
                b.Id,
                b.RemainingQuantity,
                b.PurchasePrice,
                b.ReceivedDate))
            .ToListAsync(cancellationToken);
    }
}
