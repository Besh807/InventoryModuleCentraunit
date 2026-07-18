using Inventory.API.Common;
using Inventory.Application.Interfaces;
using Inventory.Domain.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/alerts")]
public class AlertsController(IStockAlertNotifier alerts) : ApiControllerBase
{
    /// <summary>Send a test low-stock SignalR message (for verifying the hub page).</summary>
    [HttpPost("test")]
    public async Task<ActionResult<ApiResponse<object?>>> Test(CancellationToken ct)
    {
        await alerts.NotifyLowStockAsync(
            new StockBelowThresholdEvent(
                Guid.Empty,
                "TEST PRODUCT",
                Guid.Empty,
                "TEST WAREHOUSE",
                3,
                10),
            ct);

        return OkEmpty("Test alert sent to SignalR clients");
    }
}
