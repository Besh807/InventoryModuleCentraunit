using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Inventory.API.Common;
using Inventory.Domain.Exceptions;

namespace Inventory.API.Middleware;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await WriteErrorAsync(context, ex);
        }
    }

    private async Task WriteErrorAsync(HttpContext context, Exception ex)
    {
        var (status, message) = ex switch
        {
            ValidationException => (HttpStatusCode.BadRequest, "Validation failed"),
            NotFoundException => (HttpStatusCode.NotFound, ex.Message),
            InsufficientStockException => (HttpStatusCode.Conflict, ex.Message),
            ConcurrencyConflictException => (HttpStatusCode.Conflict, ex.Message),
            DomainException => (HttpStatusCode.BadRequest, ex.Message),
            _ => (HttpStatusCode.InternalServerError, "Unexpected error")
        };

        if (status == HttpStatusCode.InternalServerError)
            logger.LogError(ex, "Unhandled exception");
        else
            logger.LogWarning(ex, "Handled domain/validation error");

        IReadOnlyList<ApiError>? errors = null;
        if (ex is ValidationException vex)
        {
            errors = vex.Errors
                .Select(e => new ApiError { Field = e.PropertyName, Message = e.ErrorMessage })
                .ToList();
        }
        else if (status != HttpStatusCode.InternalServerError)
        {
            errors = [new ApiError { Message = ex.Message }];
        }

        var body = ApiResponse.Fail(message, (int)status, errors);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)status;
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
