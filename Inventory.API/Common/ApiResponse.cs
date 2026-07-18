namespace Inventory.API.Common;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int StatusCode { get; init; }
    public T? Data { get; init; }
    public IReadOnlyList<ApiError>? Errors { get; init; }

    public static ApiResponse<T> Ok(T data, string message = "Success", int statusCode = StatusCodes.Status200OK)
        => new()
        {
            Success = true,
            Message = message,
            StatusCode = statusCode,
            Data = data
        };

    public static ApiResponse<T> Fail(
        string message,
        int statusCode,
        IReadOnlyList<ApiError>? errors = null)
        => new()
        {
            Success = false,
            Message = message,
            StatusCode = statusCode,
            Data = default,
            Errors = errors
        };
}

public sealed class ApiError
{
    public string? Field { get; init; }
    public string Message { get; init; } = string.Empty;
}

/// <summary>Non-generic helpers for void-style responses.</summary>
public static class ApiResponse
{
    public static ApiResponse<object?> Ok(string message = "Success", int statusCode = StatusCodes.Status200OK)
        => ApiResponse<object?>.Ok(null, message, statusCode);

    public static ApiResponse<object?> Fail(
        string message,
        int statusCode,
        IReadOnlyList<ApiError>? errors = null)
        => ApiResponse<object?>.Fail(message, statusCode, errors);
}
