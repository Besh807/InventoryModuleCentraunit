using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class ProductRepository(InventoryDbContext db) : Repository<Product>(db), IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().OrderBy(p => p.Name).ToListAsync(cancellationToken);
}

public sealed class WarehouseRepository(InventoryDbContext db) : Repository<Warehouse>(db), IWarehouseRepository
{
    public async Task<IReadOnlyList<Warehouse>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().OrderBy(w => w.Name).ToListAsync(cancellationToken);
}

public sealed class SupplierRepository(InventoryDbContext db) : Repository<Supplier>(db), ISupplierRepository
{
    public async Task<IReadOnlyList<Supplier>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().OrderBy(s => s.Name).ToListAsync(cancellationToken);
}

public sealed class StockTransferRepository(InventoryDbContext db)
    : Repository<StockTransfer>(db), IStockTransferRepository;
