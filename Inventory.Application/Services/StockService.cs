using FluentValidation;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Events;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface IStockService
{
    Task<Guid> ReceiveAsync(ReceiveStockRequest request, CancellationToken cancellationToken = default);
    Task<SellProductResult> SellAsync(SellProductRequest request, CancellationToken cancellationToken = default);
}

public sealed class StockService(
    IUnitOfWork uow,
    IStockAlertNotifier alerts,
    IValidator<ReceiveStockRequest> receiveValidator,
    IValidator<SellProductRequest> sellValidator) : IStockService
{
    public async Task<Guid> ReceiveAsync(ReceiveStockRequest request, CancellationToken cancellationToken = default)
    {
        await RequestValidator.ValidateAsync(receiveValidator, request, cancellationToken);

        if (!await uow.Products.ExistsAsync(request.ProductId, cancellationToken))
            throw new NotFoundException($"Product {request.ProductId} not found.");
        if (!await uow.Warehouses.ExistsAsync(request.WarehouseId, cancellationToken))
            throw new NotFoundException($"Warehouse {request.WarehouseId} not found.");
        if (!await uow.Suppliers.ExistsAsync(request.SupplierId, cancellationToken))
            throw new NotFoundException($"Supplier {request.SupplierId} not found.");

        var batch = new StockBatch
        {
            ProductId = request.ProductId,
            WarehouseId = request.WarehouseId,
            SupplierId = request.SupplierId,
            PurchasePrice = request.PurchasePrice,
            OriginalQuantity = request.Quantity,
            RemainingQuantity = request.Quantity,
            ReceivedDate = request.ReceivedDate ?? DateTime.UtcNow,
            RowVersion = Guid.NewGuid().ToByteArray()
        };

        uow.StockBatches.Add(batch);
        uow.StockTransactions.Add(new StockTransaction
        {
            StockBatchId = batch.Id,
            ProductId = request.ProductId,
            SupplierId = request.SupplierId,
            Type = StockTransactionType.In,
            Quantity = request.Quantity,
            Cost = request.PurchasePrice * request.Quantity
        });

        await uow.SaveChangesAsync(cancellationToken);
        return batch.Id;
    }

    public async Task<SellProductResult> SellAsync(SellProductRequest request, CancellationToken cancellationToken = default)
    {
        await RequestValidator.ValidateAsync(sellValidator, request, cancellationToken);

        var product = await uow.Products.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException($"Product {request.ProductId} not found.");

        var warehouse = await uow.Warehouses.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new NotFoundException($"Warehouse {request.WarehouseId} not found.");

        await uow.BeginTransactionAsync(cancellationToken);

        try
        {
            var batches = await uow.StockBatches.GetAvailableFifoAsync(
                request.ProductId, request.WarehouseId, cancellationToken);

            var available = batches.Sum(b => b.RemainingQuantity);
            if (available < request.Quantity)
                throw new InsufficientStockException(
                    $"Not enough stock. Requested {request.Quantity}, available {available}.");

            var remainingToSell = request.Quantity;
            var lines = new List<SellLineDto>();

            foreach (var batch in batches)
            {
                if (remainingToSell == 0) break;

                var take = Math.Min(batch.RemainingQuantity, remainingToSell);
                batch.RemainingQuantity -= take;
                remainingToSell -= take;

                uow.StockTransactions.Add(new StockTransaction
                {
                    StockBatchId = batch.Id,
                    ProductId = product.Id,
                    SupplierId = batch.SupplierId,
                    Type = StockTransactionType.Out,
                    Quantity = take,
                    Cost = batch.PurchasePrice * take
                });
                lines.Add(new SellLineDto(batch.Id, batch.SupplierId, take, batch.PurchasePrice));
            }

            await uow.SaveChangesAsync(cancellationToken);
            await uow.CommitTransactionAsync(cancellationToken);

            var totalLeft = await uow.StockBatches.GetRemainingQuantityAsync(
                request.ProductId, request.WarehouseId, cancellationToken);

            if (totalLeft <= product.LowStockThreshold)
            {
                await alerts.NotifyLowStockAsync(
                    new StockBelowThresholdEvent(
                        product.Id,
                        product.Name,
                        warehouse.Id,
                        warehouse.Name,
                        totalLeft,
                        product.LowStockThreshold),
                    cancellationToken);
            }

            return new SellProductResult(lines, request.Quantity);
        }
        catch
        {
            await uow.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
