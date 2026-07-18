using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<InventoryDbContext>>();

        await db.Database.MigrateAsync();

        if (await db.Products.AnyAsync())
            return;

        logger.LogInformation("Seeding demo inventory data...");

        var wh1 = new Warehouse { Name = "Main Warehouse", Location = "Cairo" };
        var wh2 = new Warehouse { Name = "Branch North", Location = "Alexandria" };

        var supplierA = new Supplier { Name = "Supplier Alpha", Contact = "alpha@example.com" };
        var supplierB = new Supplier { Name = "Supplier Beta", Contact = "beta@example.com" };

        var product = new Product
        {
            Name = "Wireless Mouse",
            Sku = "MOUSE-001",
            Category = "Electronics",
            LowStockThreshold = 10
        };

        db.Warehouses.AddRange(wh1, wh2);
        db.Suppliers.AddRange(supplierA, supplierB);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var batch1 = new StockBatch
        {
            ProductId = product.Id,
            WarehouseId = wh1.Id,
            SupplierId = supplierA.Id,
            PurchasePrice = 50m,
            OriginalQuantity = 40,
            RemainingQuantity = 40,
            ReceivedDate = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
            RowVersion = Guid.NewGuid().ToByteArray()
        };

        var batch2 = new StockBatch
        {
            ProductId = product.Id,
            WarehouseId = wh1.Id,
            SupplierId = supplierB.Id,
            PurchasePrice = 45m,
            OriginalQuantity = 30,
            RemainingQuantity = 30,
            ReceivedDate = new DateTime(2026, 4, 5, 0, 0, 0, DateTimeKind.Utc),
            RowVersion = Guid.NewGuid().ToByteArray()
        };

        db.StockBatches.AddRange(batch1, batch2);
        await db.SaveChangesAsync();

        logger.LogInformation("Seed complete. ProductId={ProductId}, Warehouse1={Wh1}, SupplierA={Sa}",
            product.Id, wh1.Id, supplierA.Id);
    }
}
