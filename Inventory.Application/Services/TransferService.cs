using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using FluentValidation;

namespace Inventory.Application.Services;

public interface ITransferService
{
    Task<Guid> InitiateAsync(InitiateTransferRequest request, CancellationToken cancellationToken = default);
    Task ReceiveAsync(Guid transferId, CancellationToken cancellationToken = default);
}

public sealed class TransferService(
    IUnitOfWork uow,
    IValidator<InitiateTransferRequest> initiateValidator) : ITransferService
{
    public async Task<Guid> InitiateAsync(InitiateTransferRequest request, CancellationToken cancellationToken = default)
    {
        await RequestValidator.ValidateAsync(initiateValidator, request, cancellationToken);

        if (!await uow.Products.ExistsAsync(request.ProductId, cancellationToken))
            throw new NotFoundException($"Product {request.ProductId} not found.");

        await uow.BeginTransactionAsync(cancellationToken);
        try
        {
            var batches = await uow.StockBatches.GetAvailableFifoAsync(
                request.ProductId, request.SourceWarehouseId, cancellationToken);

            var available = batches.Sum(b => b.RemainingQuantity);
            if (available < request.Quantity)
                throw new InsufficientStockException(
                    $"Not enough stock to transfer. Requested {request.Quantity}, available {available}.");

            var transfer = new StockTransfer
            {
                ProductId = request.ProductId,
                SourceWarehouseId = request.SourceWarehouseId,
                DestinationWarehouseId = request.DestinationWarehouseId,
                Quantity = request.Quantity,
                Status = TransferStatus.InTransit,
                SupplierId = batches[0].SupplierId
            };
            uow.StockTransfers.Add(transfer);

            var remaining = request.Quantity;
            decimal totalCost = 0;
            foreach (var batch in batches)
            {
                if (remaining == 0) break;
                var take = Math.Min(batch.RemainingQuantity, remaining);
                batch.RemainingQuantity -= take;
                remaining -= take;
                totalCost += batch.PurchasePrice * take;

                uow.StockTransactions.Add(new StockTransaction
                {
                    StockBatchId = batch.Id,
                    ProductId = request.ProductId,
                    SupplierId = batch.SupplierId,
                    Type = StockTransactionType.Transfer,
                    Quantity = take,
                    Cost = batch.PurchasePrice * take
                });
            }

            transfer.UnitCost = totalCost / request.Quantity;

            await uow.SaveChangesAsync(cancellationToken);
            await uow.CommitTransactionAsync(cancellationToken);
            return transfer.Id;
        }
        catch
        {
            await uow.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task ReceiveAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        if (transferId == Guid.Empty)
            throw new DomainException("TransferId is required.");

        await uow.BeginTransactionAsync(cancellationToken);
        try
        {
            var transfer = await uow.StockTransfers.GetByIdAsync(transferId, cancellationToken)
                ?? throw new NotFoundException($"Transfer {transferId} not found.");

            if (transfer.Status != TransferStatus.InTransit)
                throw new DomainException($"Transfer is {transfer.Status}, expected InTransit.");

            var destBatch = new StockBatch
            {
                ProductId = transfer.ProductId,
                WarehouseId = transfer.DestinationWarehouseId,
                SupplierId = transfer.SupplierId,
                PurchasePrice = transfer.UnitCost,
                OriginalQuantity = transfer.Quantity,
                RemainingQuantity = transfer.Quantity,
                ReceivedDate = DateTime.UtcNow,
                RowVersion = Guid.NewGuid().ToByteArray()
            };

            uow.StockBatches.Add(destBatch);
            uow.StockTransactions.Add(new StockTransaction
            {
                StockBatchId = destBatch.Id,
                ProductId = transfer.ProductId,
                SupplierId = transfer.SupplierId,
                Type = StockTransactionType.In,
                Quantity = transfer.Quantity,
                Cost = transfer.UnitCost * transfer.Quantity
            });

            transfer.Status = TransferStatus.Received;
            transfer.DestinationBatchId = destBatch.Id;

            await uow.SaveChangesAsync(cancellationToken);
            await uow.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await uow.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
