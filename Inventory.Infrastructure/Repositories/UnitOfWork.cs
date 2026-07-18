using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Exceptions;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Inventory.Infrastructure.Repositories;

public sealed class UnitOfWork(
    InventoryDbContext db,
    IProductRepository products,
    IWarehouseRepository warehouses,
    ISupplierRepository suppliers,
    IStockBatchRepository stockBatches,
    IStockTransactionRepository stockTransactions,
    IStockTransferRepository stockTransfers) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public IProductRepository Products => products;
    public IWarehouseRepository Warehouses => warehouses;
    public ISupplierRepository Suppliers => suppliers;
    public IStockBatchRepository StockBatches => stockBatches;
    public IStockTransactionRepository StockTransactions => stockTransactions;
    public IStockTransferRepository StockTransfers => stockTransfers;

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        => _transaction = await db.Database.BeginTransactionAsync(cancellationToken);

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) return;
        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                "Data was updated by another user. Please retry.");
        }
    }
}
