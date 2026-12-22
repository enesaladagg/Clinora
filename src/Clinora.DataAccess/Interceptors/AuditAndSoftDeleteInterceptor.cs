using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Clinora.DataAccess.Interceptors;

/// <summary>Stamps audit columns and rewrites physical deletes into soft deletes.</summary>
public sealed class AuditAndSoftDeleteInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public AuditAndSoftDeleteInterceptor(ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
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

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var userId = _currentUser.UserId;

        var log = new List<AuditEntry>();
        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>().ToList())
        {
            Record(entry, userId, log);
            switch (entry.State)
            {
                case EntityState.Added:
                    // A preset value is kept so that imported history keeps its dates.
                    if (entry.Entity.CreatedAt == default)
                    {
                        entry.Entity.CreatedAt = now;
                    }

                    entry.Entity.CreatedBy ??= userId;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                    break;

                case EntityState.Deleted:
                    // Only the soft delete columns are written; other pending edits are discarded.
                    entry.State = EntityState.Unchanged;
                    entry.Property(e => e.IsDeleted).CurrentValue = true;
                    entry.Property(e => e.DeletedAt).CurrentValue = now;
                    entry.Property(e => e.DeletedBy).CurrentValue = userId;
                    break;
            }
        }

        foreach (var line in log)
        {
            line.CreatedAt = now;
            line.CreatedBy = userId;
            context.Add(line);
        }
    }

    /// <summary>Work without a signed-in user, such as seeding, is not an action of anybody.</summary>
    private static void Record(EntityEntry<BaseEntity> entry, Guid? userId, List<AuditEntry> log)
    {
        if (userId is null || entry.Entity is AuditEntry)
        {
            return;
        }

        AuditAction? action = entry.State switch
        {
            EntityState.Added => AuditAction.Created,
            EntityState.Modified => AuditAction.Updated,
            EntityState.Deleted => AuditAction.Deleted,
            _ => null,
        };
        if (action is not { } happened)
        {
            return;
        }

        // Field names only; the values may be medical data.
        var fields = happened == AuditAction.Updated
            ? string.Join(", ", entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name))
            : null;
        log.Add(new AuditEntry(happened, entry.Metadata.ClrType.Name, entry.Entity.Id, fields));
    }
}
