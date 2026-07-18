using Inventory.API.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/catalog")]
public class CatalogController(ICatalogService catalogService) : ApiControllerBase
{
    [HttpGet("products")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductDto>>>> Products(CancellationToken ct)
        => OkResponse(await catalogService.GetProductsAsync(ct), "Products retrieved");

    [HttpGet("warehouses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WarehouseDto>>>> Warehouses(CancellationToken ct)
        => OkResponse(await catalogService.GetWarehousesAsync(ct), "Warehouses retrieved");

    [HttpGet("suppliers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierDto>>>> Suppliers(CancellationToken ct)
        => OkResponse(await catalogService.GetSuppliersAsync(ct), "Suppliers retrieved");
}
