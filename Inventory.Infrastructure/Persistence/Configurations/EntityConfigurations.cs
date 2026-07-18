using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Category).HasMaxLength(100).IsRequired();
        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasIndex(p => p.Category); // report filter
    }
}

public class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Location).HasMaxLength(300).IsRequired();
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Contact).HasMaxLength(200);
    }
}

public class StockBatchConfiguration : IEntityTypeConfiguration<StockBatch>
{
    public void Configure(EntityTypeBuilder<StockBatch> builder)
    {
        builder.Property(b => b.PurchasePrice).HasPrecision(18, 2);
        builder.Property(b => b.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        // Fast lookup for FIFO sell / stock checks
        builder.HasIndex(b => new { b.ProductId, b.WarehouseId, b.RemainingQuantity });
        // Report filters
        builder.HasIndex(b => new { b.ProductId, b.WarehouseId });
        builder.HasIndex(b => new { b.SupplierId, b.ReceivedDate });
        builder.HasIndex(b => b.ReceivedDate);

        builder.HasOne(b => b.Product).WithMany().HasForeignKey(b => b.ProductId);
        builder.HasOne(b => b.Supplier).WithMany().HasForeignKey(b => b.SupplierId);
        builder.HasOne(b => b.Warehouse).WithMany().HasForeignKey(b => b.WarehouseId);
    }
}

public class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.Property(t => t.Cost).HasPrecision(18, 2);

        // Reporting: sales by supplier / date range
        builder.HasIndex(t => new { t.CreatedAt, t.SupplierId });
        builder.HasIndex(t => new { t.ProductId, t.Type, t.CreatedAt });
        builder.HasIndex(t => t.StockBatchId);

        builder.HasOne(t => t.StockBatch).WithMany().HasForeignKey(t => t.StockBatchId);
        builder.HasOne(t => t.Product).WithMany().HasForeignKey(t => t.ProductId);
        builder.HasOne(t => t.Supplier).WithMany().HasForeignKey(t => t.SupplierId);
    }
}

public class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.Property(t => t.UnitCost).HasPrecision(18, 2);
        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => new { t.ProductId, t.Status });

        builder.HasOne(t => t.SourceWarehouse).WithMany().HasForeignKey(t => t.SourceWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.DestinationWarehouse).WithMany().HasForeignKey(t => t.DestinationWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Product).WithMany().HasForeignKey(t => t.ProductId);
    }
}
