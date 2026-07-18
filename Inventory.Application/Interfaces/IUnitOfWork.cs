using Inventory.Application.Interfaces.Repositories;

namespace Inventory.Application.Interfaces;

public interface IUnitOfWork
{
    IProductRepository Products { get; }
    IWarehouseRepository Warehouses { get; }
    ISupplierRepository Suppliers { get; }
    IStockBatchRepository StockBatches { get; }
    IStockTransactionRepository StockTransactions { get; }
    IStockTransferRepository StockTransfers { get; }

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
