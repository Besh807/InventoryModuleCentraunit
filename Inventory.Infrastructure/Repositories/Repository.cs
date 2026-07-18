using Inventory.Domain.Common;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public class Repository<T>(InventoryDbContext db) : Application.Interfaces.Repositories.IRepository<T>
    where T : BaseEntity
{
    protected InventoryDbContext Db { get; } = db;
    protected DbSet<T> Set => Db.Set<T>();

    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(e => e.Id == id, cancellationToken);

    public virtual void Add(T entity) => Set.Add(entity);

    public virtual void AddRange(IEnumerable<T> entities) => Set.AddRange(entities);
}
