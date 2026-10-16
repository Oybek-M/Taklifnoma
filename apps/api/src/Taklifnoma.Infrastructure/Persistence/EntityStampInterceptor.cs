using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Taklifnoma.Domain.Common;
using Taklifnoma.Domain.Entities;

namespace Taklifnoma.Infrastructure.Persistence;

/// <summary>
/// Stamps <c>created_at</c> and <c>updated_at</c>, turns deletes of soft-deletable entities into updates of
/// <c>deleted_at</c>, and keeps <see cref="AuditEvent"/> append-only.
/// </summary>
public sealed class EntityStampInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().ToUniversalTime();

        // ToList(): changing an entry state below must not disturb the enumeration.
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditEvent && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException("Audit events are append-only and cannot be modified or deleted.");
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity is IHasCreatedAt created && created.CreatedAt == default)
                    {
                        created.CreatedAt = now;
                    }

                    if (entry.Entity is IHasUpdatedAt updatedOnAdd)
                    {
                        updatedOnAdd.UpdatedAt = now;
                    }

                    break;

                case EntityState.Modified:
                    StampModified(entry, now);
                    break;

                case EntityState.Deleted when entry.Entity is ISoftDeletable softDeletable:
                    softDeletable.DeletedAt = now;
                    entry.State = EntityState.Modified;
                    StampModified(entry, now);
                    break;
            }
        }
    }

    private static void StampModified(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry, DateTimeOffset now)
    {
        if (entry.Entity is IHasUpdatedAt updated)
        {
            updated.UpdatedAt = now;
        }

        if (entry.Entity is IHasCreatedAt)
        {
            // The creation time never changes after the first save.
            entry.Property(nameof(IHasCreatedAt.CreatedAt)).IsModified = false;
        }
    }
}
