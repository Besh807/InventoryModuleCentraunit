using Inventory.Domain.Common;

namespace Inventory.Domain.Entities;

public class StockBatch : BaseEntity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public decimal PurchasePrice { get; set; }
    public int OriginalQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public DateTime ReceivedDate { get; set; }

    /// <summary>Optimistic concurrency token (SQL Server rowversion).</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
