using Inventory.Domain.Common;

namespace Inventory.Domain.Entities;

public class Supplier : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Contact { get; set; } = string.Empty;
}
