using FluentValidation;

namespace Inventory.Application.Common;

public static class RequestValidator
{
    public static async Task ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken ct = default)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }
}
