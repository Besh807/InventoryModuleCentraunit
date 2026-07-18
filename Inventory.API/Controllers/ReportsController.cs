using Inventory.API.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/reports")]
public class ReportsController(IReportService reportService) : ApiControllerBase
{
    [HttpGet("inventory")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryReportItemDto>>>> Inventory(
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? supplierId,
        [FromQuery] string? category,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct)
    {
        var result = await reportService.GetInventoryAsync(
            warehouseId, supplierId, category, fromDate, toDate, ct);
        return OkResponse(result, "Inventory report");
    }

    [HttpGet("sales-by-supplier")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesBySupplierItemDto>>>> SalesBySupplier(
        [FromQuery] Guid? productId,
        [FromQuery] Guid? supplierId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct)
    {
        var result = await reportService.GetSalesBySupplierAsync(
            productId, supplierId, fromDate, toDate, ct);
        return OkResponse(result, "Sales by supplier report");
    }
}
