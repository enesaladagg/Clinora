using System.Linq.Expressions;
using Clinora.Entities.Common;

namespace Clinora.DataAccess.Repositories;

/// <summary>Basic persistence operations. Queryables are deliberately not exposed.</summary>
public interface IRepository<TEntity>
    where TEntity : BaseEntity
{
    /// <summary>Returns a tracked entity, or null when missing or soft deleted.</summary>
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns untracked entities for display.</summary>
    Task<IReadOnlyList<TEntity>> ListAsync(
        Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);

    /// <summary>Untracked entities with the given navigations loaded.</summary>
    Task<IReadOnlyList<TEntity>> ListWithAsync(
        Expression<Func<TEntity, bool>>? predicate,
        CancellationToken cancellationToken,
        params Expression<Func<TEntity, object?>>[] includes);

    /// <summary>First tracked match with the given navigations loaded, for modification.</summary>
    Task<TEntity?> FindWithAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken,
        params Expression<Func<TEntity, object?>>[] includes);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);

    void Add(TEntity entity);

    /// <summary>Soft deletes the entity on the next save.</summary>
    void Remove(TEntity entity);

    /// <summary>Makes the next save fail if the row changed since the given version was read.</summary>
    void SetExpectedVersion(TEntity entity, uint version);
}
