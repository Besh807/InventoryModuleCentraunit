using Inventory.Domain.Common;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public class StockTransfer : BaseEntity
{
    public Guid SourceWarehouseId { get; set; }
    public Warehouse SourceWarehouse { get; set; } = null!;

    public Guid DestinationWarehouseId { get; set; }
    public Warehouse DestinationWarehouse { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public TransferStatus Status { get; set; } = TransferStatus.Created;

    /// <summary>Weighted average unit cost captured at initiate (for destination batch).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Primary supplier attribution for the transferred qty (first FIFO batch).</summary>
    public Guid SupplierId { get; set; }

    public Guid? DestinationBatchId { get; set; }
}
