using Clinora.DataAccess.Repositories;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;

namespace Clinora.Business.Common;

internal static class PersistenceExtensions
{
    /// <summary>
    /// Saves the use case. Database errors arrive already translated by the data access layer, so
    /// this layer knows nothing about Entity Framework or PostgreSQL.
    /// </summary>
    public static Task CommitAsync(this IUnitOfWork work, CancellationToken cancellationToken)
        => work.SaveChangesAsync(cancellationToken);

    public static async Task<TEntity> RequireAsync<TEntity>(
        this IRepository<TEntity> repository, Guid id, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => await repository.GetByIdAsync(id, cancellationToken) ?? throw new EntityNotFoundException();
}
