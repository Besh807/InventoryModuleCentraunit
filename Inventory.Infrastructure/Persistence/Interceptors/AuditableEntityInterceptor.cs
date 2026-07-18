using Inventory.Application.Interfaces;
using Inventory.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Inventory.Infrastructure.Persistence.Interceptors;

public sealed class AuditableEntityInterceptor(ICurrentUserService currentUser) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context is null) return;

        var now = DateTime.UtcNow;
        var user = currentUser.UserId;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = user;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.LastModifiedAt = now;
                entry.Entity.LastModifiedBy = user;
            }

            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.LastModifiedAt = now;
                entry.Entity.LastModifiedBy = user;
            }
        }

        // App-managed RowVersion (SQLite). SQL Server rowversion is DB-generated — skip it.
        foreach (var entry in context.ChangeTracker.Entries<Domain.Entities.StockBatch>())
        {
            var prop = entry.Property(x => x.RowVersion);
            var isDbGenerated = prop.Metadata.ValueGenerated == ValueGenerated.OnAddOrUpdate;
            if (isDbGenerated) continue;

            if (entry.State == EntityState.Added && (entry.Entity.RowVersion is null || entry.Entity.RowVersion.Length == 0))
                entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();

            if (entry.State == EntityState.Modified)
                entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
        }
    }
}
