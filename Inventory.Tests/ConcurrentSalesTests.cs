using Inventory.Application.DTOs;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Application.Services;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Persistence.Interceptors;
using Inventory.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using FluentValidation;
using Inventory.Application.Validators;

namespace Inventory.Tests;

public class ConcurrentSalesTests
{
    private static async Task<(ServiceProvider Provider, SqliteConnection KeepAlive)> BuildAsync(string dbName)
    {
        var cs = $"Data Source={dbName};Mode=Memory;Cache=Shared";
        var keepAlive = new SqliteConnection(cs);
        await keepAlive.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICurrentUserService, TestUser>();
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<InventoryDbContext>(opt => opt.UseSqlite(cs));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IStockBatchRepository, StockBatchRepository>();
        services.AddScoped<IStockTransactionRepository, StockTransactionRepository>();
        services.AddScoped<IStockTransferRepository, StockTransferRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IStockAlertNotifier, NoOpStockAlertNotifier>();

        services.AddScoped<IValidator<SellProductRequest>, SellProductRequestValidator>();
        services.AddScoped<IValidator<ReceiveStockRequest>, ReceiveStockRequestValidator>();
        services.AddScoped<IStockService, StockService>();

        return (services.BuildServiceProvider(), keepAlive);
    }

    private sealed class NoOpStockAlertNotifier : IStockAlertNotifier
    {
        public Task NotifyLowStockAsync(Domain.Events.StockBelowThresholdEvent alert, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    [Fact]
    public async Task Two_concurrent_sales_of_limited_stock_one_succeeds_one_fails()
    {
        var (root, keepAlive) = await BuildAsync("ConcurrencyDb");
        await using var _ = keepAlive;
        await using var __ = root;

        Guid productId;
        Guid warehouseId;

        using (var scope = root.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await db.Database.EnsureCreatedAsync();

            var product = new Product
            {
                Name = "Limited Item",
                Sku = "LIM-1",
                Category = "Test",
                LowStockThreshold = 0
            };
            var warehouse = new Warehouse { Name = "WH", Location = "Test" };
            var supplier = new Supplier { Name = "S", Contact = "s@t.com" };
            db.AddRange(product, warehouse, supplier);
            await db.SaveChangesAsync();

            db.StockBatches.Add(new StockBatch
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                SupplierId = supplier.Id,
                PurchasePrice = 10,
                OriginalQuantity = 1,
                RemainingQuantity = 1,
                ReceivedDate = DateTime.UtcNow,
                RowVersion = Guid.NewGuid().ToByteArray()
            });
            await db.SaveChangesAsync();

            productId = product.Id;
            warehouseId = warehouse.Id;
        }

        async Task<Exception?> SellAsync()
        {
            try
            {
                using var scope = root.CreateScope();
                var stock = scope.ServiceProvider.GetRequiredService<IStockService>();
                await stock.SellAsync(new SellProductRequest(productId, warehouseId, 1));
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var results = await Task.WhenAll(SellAsync(), SellAsync());

        var successes = results.Count(r => r is null);
        var failures = results.Where(r => r is not null).Select(r => r!).ToList();

        successes.Should().Be(1);
        failures.Should().HaveCount(1);
        failures[0].Should().Match(e =>
            e is InsufficientStockException
            || e is ConcurrencyConflictException
            || e is DbUpdateConcurrencyException);

        using var verifyScope = root.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var remaining = await verifyDb.StockBatches.SumAsync(b => b.RemainingQuantity);
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Sell_uses_FIFO_across_batches()
    {
        var (root, keepAlive) = await BuildAsync("FifoDb");
        await using var _ = keepAlive;
        await using var __ = root;

        using var scope = root.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var stock = scope.ServiceProvider.GetRequiredService<IStockService>();
        await db.Database.EnsureCreatedAsync();

        var product = new Product { Name = "P", Sku = "P1", Category = "C", LowStockThreshold = 0 };
        var wh = new Warehouse { Name = "W", Location = "L" };
        var s1 = new Supplier { Name = "Old", Contact = "o" };
        var s2 = new Supplier { Name = "New", Contact = "n" };
        db.AddRange(product, wh, s1, s2);
        await db.SaveChangesAsync();

        db.AddRange(
            new StockBatch
            {
                ProductId = product.Id,
                WarehouseId = wh.Id,
                SupplierId = s1.Id,
                PurchasePrice = 5,
                OriginalQuantity = 5,
                RemainingQuantity = 5,
                ReceivedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                RowVersion = Guid.NewGuid().ToByteArray()
            },
            new StockBatch
            {
                ProductId = product.Id,
                WarehouseId = wh.Id,
                SupplierId = s2.Id,
                PurchasePrice = 8,
                OriginalQuantity = 5,
                RemainingQuantity = 5,
                ReceivedDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                RowVersion = Guid.NewGuid().ToByteArray()
            });
        await db.SaveChangesAsync();

        var result = await stock.SellAsync(new SellProductRequest(product.Id, wh.Id, 7));

        result.TotalSold.Should().Be(7);
        result.Lines.Should().HaveCount(2);
        result.Lines[0].SupplierId.Should().Be(s1.Id);
        result.Lines[0].Quantity.Should().Be(5);
        result.Lines[1].SupplierId.Should().Be(s2.Id);
        result.Lines[1].Quantity.Should().Be(2);
    }

    private sealed class TestUser : ICurrentUserService
    {
        public string UserId => "test";
    }
}
