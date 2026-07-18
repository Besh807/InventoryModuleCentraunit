using Inventory.API.Common;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[Authorize]
[ApiController]
[Route("api/transfers")]
public class TransfersController(ITransferService transferService) : ApiControllerBase
{
    [HttpPost("initiate")]
    public async Task<ActionResult<ApiResponse<Guid>>> Initiate(
        [FromBody] InitiateTransferRequest request,
        CancellationToken ct)
    {
        var id = await transferService.InitiateAsync(request, ct);
        return OkResponse(id, "Transfer initiated");
    }

    [HttpPost("{transferId:guid}/receive")]
    public async Task<ActionResult<ApiResponse<object?>>> Receive(Guid transferId, CancellationToken ct)
    {
        await transferService.ReceiveAsync(transferId, ct);
        return OkEmpty("Transfer received");
    }
}
