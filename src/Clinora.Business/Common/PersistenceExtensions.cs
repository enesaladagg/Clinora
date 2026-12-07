using Clinora.DataAccess.Repositories;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinora.Business.Common;

internal static class PersistenceExtensions
{
    /// <summary>Saves and turns database errors into messages the user can act on.</summary>
    public static async Task CommitAsync(this IUnitOfWork work, CancellationToken cancellationToken)
    {
        try
        {
            await work.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                "Kayıt başka bir işlem tarafından değiştirildi. Yenileyip tekrar deneyin.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgres)
        {
            var message = postgres.SqlState switch
            {
                PostgresErrorCodes.ExclusionViolation when postgres.ConstraintName == "ex_appointments_patient_overlap"
                    => "Hastanın bu saatte başka bir randevusu var.",
                PostgresErrorCodes.ExclusionViolation => "Doktorun bu saatte başka bir randevusu var.",
                PostgresErrorCodes.UniqueViolation => "Aynı bilgilerle bir kayıt zaten var.",
                _ => null,
            };

            if (message is null)
            {
                throw;
            }

            throw new DomainException(message, exception);
        }
    }

    public static async Task<TEntity> RequireAsync<TEntity>(
        this IRepository<TEntity> repository, Guid id, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => await repository.GetByIdAsync(id, cancellationToken) ?? throw new EntityNotFoundException();
}
