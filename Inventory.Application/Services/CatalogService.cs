using Inventory.Application.DTOs;
using Inventory.Application.Interfaces;

namespace Inventory.Application.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default);
}

public sealed class CatalogService(IUnitOfWork uow) : ICatalogService
{
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        var items = await uow.Products.GetAllAsync(cancellationToken);
        return items.Select(p => new ProductDto(p.Id, p.Name, p.Sku, p.Category, p.LowStockThreshold)).ToList();
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(CancellationToken cancellationToken = default)
    {
        var items = await uow.Warehouses.GetAllAsync(cancellationToken);
        return items.Select(w => new WarehouseDto(w.Id, w.Name, w.Location)).ToList();
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default)
    {
        var items = await uow.Suppliers.GetAllAsync(cancellationToken);
        return items.Select(s => new SupplierDto(s.Id, s.Name, s.Contact)).ToList();
    }
}
