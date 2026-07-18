using Inventory.API.Common;
using Inventory.API.Logging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/logs")]
public class LogsController(ILogStore store) : ApiControllerBase
{
    public record LogDto(
        Guid Id,
        DateTime Timestamp,
        string Level,
        string Category,
        string Message,
        string? Exception);

    public record LogsPageDto(int Total, IReadOnlyList<LogDto> Items);

    [HttpGet]
    public ActionResult<ApiResponse<LogsPageDto>> Get(
        [FromQuery] LogLevel? minLevel,
        [FromQuery] string? search,
        [FromQuery] int take = 200)
    {
        var items = store.Query(minLevel, search, take)
            .Select(e => new LogDto(
                e.Id,
                e.Timestamp,
                e.Level.ToString(),
                e.Category,
                e.Message,
                e.Exception))
            .ToList();

        return OkResponse(new LogsPageDto(store.Count, items), "Logs retrieved");
    }

    [HttpDelete]
    public ActionResult<ApiResponse<object?>> Clear()
    {
        store.Clear();
        return OkEmpty("Logs cleared");
    }
}
