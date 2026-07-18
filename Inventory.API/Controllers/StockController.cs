using Inventory.API.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/stock")]
public class StockController(IStockService stockService) : ApiControllerBase
{
    [HttpPost("receive")]
    public async Task<ActionResult<ApiResponse<Guid>>> Receive(
        [FromBody] ReceiveStockRequest request,
        CancellationToken ct)
    {
        var id = await stockService.ReceiveAsync(request, ct);
        return CreatedResponse(id, "Stock received");
    }

    [HttpPost("sell")]
    public async Task<ActionResult<ApiResponse<SellProductResult>>> Sell(
        [FromBody] SellProductRequest request,
        CancellationToken ct)
    {
        var result = await stockService.SellAsync(request, ct);
        return OkResponse(result, "Sale completed");
    }
}
