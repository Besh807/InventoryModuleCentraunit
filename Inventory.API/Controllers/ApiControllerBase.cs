using Inventory.API.Common;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, string message = "Success")
        => Ok(ApiResponse<T>.Ok(data, message, StatusCodes.Status200OK));

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(T data, string message = "Created")
        => StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(data, message, StatusCodes.Status201Created));

    protected ActionResult<ApiResponse<object?>> OkEmpty(string message = "Success")
        => Ok(ApiResponse.Ok(message, StatusCodes.Status200OK));

    protected ActionResult FailResponse(
        string message,
        int statusCode,
        IReadOnlyList<ApiError>? errors = null)
        => StatusCode(statusCode, ApiResponse.Fail(message, statusCode, errors));
}
