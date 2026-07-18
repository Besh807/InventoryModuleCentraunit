using Inventory.Domain.Common;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public class StockTransaction : BaseEntity
{
    public Guid StockBatchId { get; set; }
    public StockBatch StockBatch { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public StockTransactionType Type { get; set; }
    public int Quantity { get; set; }
    public decimal Cost { get; set; }
}
