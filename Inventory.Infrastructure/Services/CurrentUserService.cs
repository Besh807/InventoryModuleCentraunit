using Inventory.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Inventory.Infrastructure.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public string UserId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                return user.FindFirstValue(ClaimTypes.Name)
                       ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                       ?? user.Identity.Name
                       ?? "system";
            }

            return httpContextAccessor.HttpContext?.Request.Headers["X-User-Id"].FirstOrDefault()
                   ?? "system";
        }
    }
}
