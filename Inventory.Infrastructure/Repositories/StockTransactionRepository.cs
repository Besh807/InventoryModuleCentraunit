using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class StockTransactionRepository(InventoryDbContext db)
    : Repository<StockTransaction>(db), IStockTransactionRepository
{
    public async Task<IReadOnlyList<SalesBySupplierRow>> GetSalesBySupplierAsync(
        Guid? productId,
        Guid? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = Set
            .AsNoTracking()
            .Include(t => t.Product)
            .Include(t => t.Supplier)
            .Where(t => t.Type == StockTransactionType.Out)
            .AsQueryable();

        if (productId.HasValue)
            query = query.Where(t => t.ProductId == productId.Value);

        if (supplierId.HasValue)
            query = query.Where(t => t.SupplierId == supplierId.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.CreatedAt <= toDate.Value);

        return await query
            .GroupBy(t => new
            {
                t.ProductId,
                ProductName = t.Product.Name,
                t.SupplierId,
                SupplierName = t.Supplier.Name
            })
            .Select(g => new SalesBySupplierRow(
                g.Key.ProductId,
                g.Key.ProductName,
                g.Key.SupplierId,
                g.Key.SupplierName,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.Cost)))
            .ToListAsync(cancellationToken);
    }
}
