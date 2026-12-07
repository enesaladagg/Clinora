using Clinora.DataAccess.Repositories;
using Clinora.Entities.Common;

namespace Clinora.DataAccess.UnitOfWork;

/// <summary>One short-lived database session per use case.</summary>
public interface IUnitOfWork : IAsyncDisposable
{
    IPatientRepository Patients { get; }

    IAppointmentRepository Appointments { get; }

    IClinicalRecordRepository ClinicalRecords { get; }

    IRepository<TEntity> Repository<TEntity>()
        where TEntity : BaseEntity;

    /// <summary>Persists all pending changes atomically.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs a multi-step operation in one transaction and saves before committing.</summary>
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}

public interface IUnitOfWorkFactory
{
    Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default);
}
