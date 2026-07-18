using Inventory.Domain.Events;

namespace Inventory.Application.Interfaces;

public interface IStockAlertNotifier
{
    Task NotifyLowStockAsync(StockBelowThresholdEvent alert, CancellationToken cancellationToken = default);
}
