using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Inventory.Infrastructure.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}
