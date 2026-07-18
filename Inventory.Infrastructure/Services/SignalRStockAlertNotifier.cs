using Inventory.Application.Interfaces;
using Inventory.Domain.Events;
using Inventory.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Services;

public sealed class SignalRStockAlertNotifier(
    IHubContext<NotificationHub> hub,
    ILogger<SignalRStockAlertNotifier> logger) : IStockAlertNotifier
{
    public async Task NotifyLowStockAsync(
        StockBelowThresholdEvent alert,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            productId = alert.ProductId,
            productName = alert.ProductName,
            warehouseId = alert.WarehouseId,
            warehouseName = alert.WarehouseName,
            currentQuantity = alert.CurrentQuantity,
            threshold = alert.Threshold,
            message = $"{alert.ProductName} in {alert.WarehouseName} is low: {alert.CurrentQuantity} (threshold {alert.Threshold})"
        };

        logger.LogWarning(
            "Low stock alert: {Product} @ {Warehouse} = {Qty} (threshold {Threshold})",
            alert.ProductName, alert.WarehouseName, alert.CurrentQuantity, alert.Threshold);

        await hub.Clients.All.SendAsync("LowStockWarning", payload, cancellationToken);
    }
}
